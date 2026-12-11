"""Rebuild OpenSAR annotation footprints using the exact calibrated CDSE GRD product."""

import hashlib
import json
import math
import re
import resource
import shutil
import signal
import ssl
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
import warnings
from datetime import datetime, timedelta, timezone
from pathlib import Path
from xml.etree import ElementTree

import certifi
import numpy as np
from rasterio.control import GroundControlPoint
from rasterio.errors import NotGeoreferencedWarning
from rasterio.features import geometry_mask
from rasterio.io import MemoryFile
from rasterio.transform import from_gcps, from_origin
from rasterio.warp import Resampling, reproject, transform

import copernicus_probe as cdse
from experiment import check_resources
from opensar import parse_annotation, visit_archive
from raster_probe import PATCH_SIZE, calibrated_db


PILOT_PATCHES = ("DB_OPENSAR_RFI_180", "DB_OPENSAR_RFI_219")
PILOT_GRD = "S1A_IW_GRDH_1SDV_20200320T171751_20200320T171822_031762_03A9DA_3F0E"
PILOT_COG = "S1A_IW_GRDH_1SDV_20200320T171751_20200320T171822_031762_03A9DA_5D6C_COG"
STEP = 10
MAX_SIDE = 2200
MAX_PIXELS = 2_500_000
MAX_RESPONSE = 32 * 1024**2


def read_footprints(path, patch_ids=None):
    results = {}
    masks = {}

    def collect(archive, member, name):
        if name.parent.name == "xml_labelling" and name.suffix == ".xml":
            patch_id = name.stem
            if patch_ids is None or patch_id in patch_ids:
                body = archive.extractfile(member).read(64 * 1024 + 1)
                if len(body) > 64 * 1024 or patch_id in results:
                    raise ValueError("Oversized or repeated patch annotation")
                sample = parse_annotation(body, patch_id)
                corners = ElementTree.fromstring(body).find("ProcessingData/Corner_Coord")
                if corners is None:
                    raise ValueError("Patch annotation is missing its corners")
                coordinates = []
                for tag in ("Longitude", "Latitude", "Scene_Sample", "Scene_Line"):
                    values = tuple(float(v) for v in corners.findtext(tag, "").split())
                    if len(values) != 4 or not all(math.isfinite(value) for value in values):
                        raise ValueError("Expected four finite annotated corners")
                    coordinates.append(values)
                results[patch_id] = (sample, coordinates)
        if patch_ids and name.parent.name == "binary_masks" and name.name.endswith("_MASK.png"):
            patch_id = name.stem.removesuffix("_MASK")
            if patch_id in patch_ids:
                masks[patch_id] = archive.extractfile(member).read(2 * 1024**2 + 1)
                if len(masks[patch_id]) > 2 * 1024**2:
                    raise ValueError("Mask is oversized")

    visit_archive(path, collect, max_expanded_bytes=16 * 1024**2, max_members=2500)
    if patch_ids and (results.keys() != set(patch_ids) or masks.keys() != set(patch_ids)):
        raise ValueError("Missing selected patch annotation or mask")
    return results, masks


def footprint_grid(coordinates):
    lon, lat, _, _ = coordinates
    zone = min(60, max(1, int((sum(lon) / len(lon) + 180) // 6) + 1))
    epsg = (32600 if sum(lat) > 0 else 32700) + zone
    xs, ys = transform("EPSG:4326", f"EPSG:{epsg}", lon, lat)
    polygon = list(zip(xs, ys))
    ring = polygon + [polygon[0]]
    left = math.floor(min(xs) / STEP) * STEP
    bottom = math.floor(min(ys) / STEP) * STEP
    right = math.ceil(max(xs) / STEP) * STEP
    top = math.ceil(max(ys) / STEP) * STEP
    width, height = (right - left) // STEP, (top - bottom) // STEP
    if not (0 < width <= MAX_SIDE and 0 < height <= MAX_SIDE and width * height <= MAX_PIXELS):
        raise ValueError("Crop would exceed the approved size bounds")
    return epsg, [left, bottom, right, top], width, height, {"type": "Polygon", "coordinates": [ring]}


def source_times(product):
    fields = product.split("_")
    if len(fields) != 9 or not product.startswith(("S1A_IW_GRDH_1SDV_", "S1B_IW_GRDH_1SDV_")):
        raise ValueError("Expected an exact Sentinel-1 IW high-resolution VV/VH product ID")
    return tuple(datetime.strptime(value, "%Y%m%dT%H%M%S").replace(tzinfo=timezone.utc)
                 for value in fields[4:6])


def process_payload(product, grid):
    acquired, end = source_times(product)
    epsg, bbox, width, height, polygon = grid
    return {
        "input": {
            "bounds": {"bbox": bbox, "geometry": polygon,
                       "properties": {"crs": f"http://www.opengis.net/def/crs/EPSG/0/{epsg}"}},
            "data": [{
                "type": "sentinel-1-grd",
                "dataFilter": {
                    "timeRange": {"from": acquired.isoformat(), "to": (end + timedelta(seconds=1)).isoformat()},
                    "resolution": "HIGH", "acquisitionMode": "IW", "polarization": "DV",
                },
                "processing": {
                    "backCoeff": "GAMMA0_ELLIPSOID", "orthorectify": True, "demInstance": "COPERNICUS_30",
                    "upsampling": "NEAREST", "speckleFilter": {"type": "NONE"},
                },
            }],
        },
        "output": {"width": width, "height": height, "responses": [
            {"identifier": "default", "format": {"type": "image/tiff"}},
            {"identifier": "userdata", "format": {"type": "application/json"}},
        ]},
        "evalscript": cdse.EVALSCRIPT,
    }


def read_crop(body, grid):
    epsg, bbox, width, height, polygon = grid
    with MemoryFile(body) as memory, memory.open() as raster:
        expected = from_origin(bbox[0], bbox[3], STEP, STEP)
        raster_epsg = raster.crs.to_epsg() if raster.crs is not None else None
        if (raster.driver, raster.dtypes, raster.shape, raster_epsg, raster.transform) != (
            "GTiff", ("float32",) * 3, (height, width), epsg, expected
        ):
            raise ValueError("Returned raster grid differs from the requested footprint")
        vv, vh, data_mask = raster.read()
    if not np.isin(data_mask, (0.0, 1.0)).all():
        raise ValueError("Provider validity mask is not binary")
    footprint = geometry_mask([polygon], (height, width), expected, invert=True)
    covered = footprint & (data_mask == 1)
    if not footprint.any() or not all(np.isfinite(band[covered]).all() for band in (vv, vh)):
        raise ValueError("Invalid footprint or nonfinite provider samples")
    valid = covered & (vv > 0) & (vh > 0)
    counts = {
        "footprint_pixels": int(footprint.sum()), "provider_valid_pixels": int(covered.sum()),
        "vv_nonpositive": int((covered & (vv <= 0)).sum()),
        "vh_nonpositive": int((covered & (vh <= 0)).sum()),
    }
    return np.stack((vv, vh), axis=-1), valid, covered, counts


def align_mask(body, coordinates, grid):
    epsg, bbox, width, height, _ = grid
    lon, lat, sample, line = coordinates
    xs, ys = transform("EPSG:4326", f"EPSG:{epsg}", lon, lat)
    control = [GroundControlPoint(row=r - 0.5, col=c - 0.5, x=x, y=y)
               for r, c, x, y in zip(line, sample, xs, ys, strict=True)]
    affine = from_gcps(control)
    residual = max(math.hypot(*(np.array(affine * (g.col, g.row)) - (g.x, g.y))) for g in control)
    # The mask has no source georeference of its own. Its grid comes from the XML corners.
    with warnings.catch_warnings():
        warnings.simplefilter("ignore", NotGeoreferencedWarning)
        with MemoryFile(body) as memory, memory.open() as png:
            rfi = png.read(1)
            if (png.width, png.height) != (max(sample), max(line)) or not np.isin(rfi, (0, 255)).all():
                raise ValueError("Annotation mask does not match the XML grid")
    if residual > STEP:
        raise ValueError("Four-corner mask fit exceeds a 10 metre pixel")
    aligned = np.zeros((height, width), dtype=np.uint8)
    reproject(rfi, aligned, src_crs=f"EPSG:{epsg}", dst_crs=f"EPSG:{epsg}", src_transform=affine,
              dst_transform=from_origin(bbox[0], bbox[3], STEP, STEP),
              resampling=Resampling.nearest)
    return aligned != 0, residual


def accepted_sources(product, verified_alias):
    timestamp, _ = source_times(product)
    if verified_alias is None:
        return {(product, timestamp)}
    if (
        not verified_alias.endswith("_COG")
        or verified_alias.removesuffix("_COG").rsplit("_", 1)[0] != product.rsplit("_", 1)[0]
    ):
        raise ValueError("Verified catalogue alias must be the same acquisition in COG format")
    return {(product, timestamp), (verified_alias, timestamp)}


def token_counts(valid, covered, annotation):
    def blocks(mask):
        height, width = (length // PATCH_SIZE for length in mask.shape)
        return mask[:height * PATCH_SIZE, :width * PATCH_SIZE].reshape(
            height, PATCH_SIZE, width, PATCH_SIZE
        )

    kept = blocks(valid).all(axis=(1, 3))
    possible = blocks(covered).all(axis=(1, 3))
    marked = blocks(annotation).any(axis=(1, 3))
    return {
        "complete_encoder_tokens": int(kept.sum()),
        "complete_covered_tokens": int(possible.sum()),
        "complete_encoder_tokens_touching_rfi": int((kept & marked).sum()),
        "complete_covered_tokens_touching_rfi": int((possible & marked).sum()),
    }


class ProcessClient:
    def __init__(self):
        path = Path.home() / ".microsoft" / "usersecrets" / cdse.WORKER_SECRETS_ID / "secrets.json"
        keys = json.loads(path.read_text(encoding="utf-8-sig"))
        self.opener = urllib.request.build_opener(
            cdse.NoRedirect(), urllib.request.HTTPSHandler(
                context=ssl.create_default_context(cafile=certifi.where())
            )
        )
        data = urllib.parse.urlencode({
            "grant_type": "client_credentials",
            "client_id": keys["Copernicus:ClientId"], "client_secret": keys["Copernicus:ClientSecret"],
        }).encode()
        token, _ = cdse.send(self.opener, cdse.IDENTITY, data,
                             {"Content-Type": "application/x-www-form-urlencoded"}, 65536,
                             time.monotonic() + 30)
        self.headers = {
            "Authorization": "Bearer " + json.loads(token)["access_token"],
            "Content-Type": "application/json", "Accept": "application/x-tar",
        }

    def fetch(self, product, grid, *, verified_alias=None):
        expected = accepted_sources(product, verified_alias)
        request = json.dumps(process_payload(product, grid)).encode()
        started = time.monotonic()
        raw, mime = cdse.send(self.opener, cdse.PROCESS, request, self.headers, MAX_RESPONSE,
                              started + 55)
        if mime != "application/x-tar":
            raise ValueError("Expected raster and provenance archive")
        # The ML-4 parser's cap is for its 48 x 48 request. Apply the same structure
        # checks under the separately bounded patch response envelope.
        image, details = cdse.unpack(raw, max_response=MAX_RESPONSE)
        sources = {(p["id"].removesuffix(".SAFE"), cdse.acquisition_stamp(p["date"]))
                   for p in details["products"]}
        if len(sources) != 1 or not sources <= expected:
            safe_sources = [f"{name} at {stamp.isoformat()}" for name, stamp in sorted(sources)
                            if re.fullmatch(r"S1[ABCD]_[A-Z0-9_]{45,90}", name)]
            raise ValueError("Process provenance differs from the labelled acquisition. "
                             f"Recognised public source IDs: {safe_sources}.")
        return image, {
            "request_bytes": len(request), "response_bytes": len(raw), "seconds": time.monotonic() - started,
            "label_product": product, "returned_product": next(iter(sources))[0],
            "raster_sha256": hashlib.sha256(image).hexdigest(),
            "request_sha256": hashlib.sha256(request).hexdigest(),
        }


def check_run_budget(run, additional_bytes, start):
    size = sum(p.stat().st_blocks * 512 for p in run.rglob("*") if p.is_file() and not p.is_symlink())
    check_resources(size, additional_bytes, shutil.disk_usage(run).free,
                    resource.getrusage(resource.RUSAGE_SELF).ru_maxrss, time.monotonic() - start)
    return size


def pilot(run):
    start = time.monotonic()
    check_run_budget(run, 2 * MAX_RESPONSE + 64 * 1024**2, start)
    labels, masks = read_footprints(run / "val_labels.tar.zst", PILOT_PATCHES)
    results = {}
    client = None
    for patch in PILOT_PATCHES:
        sample, coordinates = labels[patch]
        grid = footprint_grid(coordinates)
        filename = run / (patch + "_calibrated.tif")
        record = run / (patch + "_provider.json")
        if filename.exists() and record.exists():
            if filename.stat().st_size > MAX_RESPONSE or record.stat().st_size > 32768:
                raise ValueError("Cached crop or provenance record is too large")
            image = filename.read_bytes()
            measurements = json.loads(record.read_text())
            expected_request = hashlib.sha256(json.dumps(process_payload(PILOT_GRD, grid)).encode()).hexdigest()
            valid_product_ids = {name for name, _ in accepted_sources(PILOT_GRD, PILOT_COG)}
            if (
                hashlib.sha256(image).hexdigest() != measurements["raster_sha256"]
                or expected_request != measurements["request_sha256"]
                or measurements["returned_product"] not in valid_product_ids
                or measurements["label_product"] != PILOT_GRD
            ):
                raise ValueError("Cached crop or request checksum does not match")
        else:
            if client is None:
                client = ProcessClient()
            image, measurements = client.fetch(PILOT_GRD, grid, verified_alias=PILOT_COG)
            filename.write_bytes(image)
            record.write_text(json.dumps(measurements, indent=2) + "\n")
        bands, valid, covered, counts = read_crop(image, grid)
        db = calibrated_db(bands, valid, "linear_power") if valid.any() else bands
        annotation, residual = align_mask(masks[patch], coordinates, grid)
        if bool(annotation.any()) != bool(sample.label):
            raise ValueError("Label and aligned RFI mask disagree")
        measurements.update({
            "label": sample.label, "shape": list(valid.shape), "epsg": grid[0], "bbox": grid[1],
            "mask_fit_max_error_metres": residual, "valid_pixels": int(valid.sum()),
            "rfi_mask_pixels": int(annotation.sum()), "valid_rfi_mask_pixels": int((annotation & valid).sum()),
            "db_median_marked": np.median(db[annotation & valid], axis=0).tolist() if (annotation & valid).any() else None,
            "db_median_unmarked": np.median(db[~annotation & valid], axis=0).tolist() if (~annotation & valid).any() else None,
            "provider_valid_rfi_mask_pixels": int((covered & annotation).sum()),
            **token_counts(valid, covered, annotation),
            **counts,
        })
        np.savez_compressed(run / (patch + "_mask.npz"), valid=valid, rfi=annotation)
        results[patch] = measurements
    return {"patches": results, "peak_rss_bytes": resource.getrusage(resource.RUSAGE_SELF).ru_maxrss,
            "observed_run_bytes": check_run_budget(run, 0, start)}


if __name__ == "__main__":
    signal.signal(signal.SIGALRM, cdse.deadline_expired)
    signal.setitimer(signal.ITIMER_REAL, 180)
    try:
        print(json.dumps(pilot(Path(sys.argv[1])), indent=2))
    except urllib.error.HTTPError as error:
        print(f"CDSE response HTTP {error.code}.", file=sys.stderr)
        sys.exit(1)
    except (OSError, ValueError, KeyError) as error:
        print(f"Pilot stopped: {type(error).__name__}.", file=sys.stderr)
        if isinstance(error, ValueError) and not isinstance(error, json.JSONDecodeError):
            print(str(error), file=sys.stderr)
        sys.exit(1)
