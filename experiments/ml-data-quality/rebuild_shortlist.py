"""Rebuild the six maritime development crops and prepare QA evidence."""

import hashlib
import json
import math
import resource
import sys
import time
import urllib.error
import warnings
from pathlib import Path

import numpy as np
import rasterio
from rasterio.errors import NotGeoreferencedWarning
from rasterio.warp import transform

from audit_vh_zeros import tile_totals
from maritime_inventory import HELD_OUT_PASSES, pass_key
from offshore_screen import dilate
from raster_probe import complete_token_mask
from rebuild_opensar import (
    MAX_RESPONSE, STEP, ProcessClient, accepted_sources, align_mask, check_run_budget, footprint_grid,
    process_payload, read_crop, read_footprints,
)


def verified_reprocessed_alias(record, original):
    mapped, returned = record["mapped_original"], record["process_cog"]
    alias = returned["Name"].removesuffix(".SAFE")
    accepted_sources(original, alias)
    epsg = record["comparison_epsg"]
    if (mapped["Name"] != original + ".SAFE" or not returned["Online"]
            or mapped["ContentDate"] != returned["ContentDate"]
            or epsg not in range(32601, 32661) and epsg not in range(32701, 32761)):
        raise ValueError("Reprocessed product has a different acquisition time or identity")

    def corners(product):
        polygon = product["GeoFootprint"]
        if polygon["type"] != "MultiPolygon":
            raise ValueError("Expected a single product footprint")
        ((ring,),) = polygon["coordinates"]
        if len(ring) != 5 or ring[0] != ring[-1]:
            raise ValueError("Expected a closed four-corner product footprint")
        return tuple(zip(*transform("EPSG:4326", f"EPSG:{epsg}",
                                    *zip(*ring, strict=True)), strict=True))

    displacement = max(math.dist(a, b) for a, b in zip(corners(mapped), corners(returned), strict=True))
    if not math.isfinite(displacement) or displacement >= STEP:
        raise ValueError("Reprocessed footprint differs by at least one requested pixel")
    return alias, displacement


def load_shortlist(path, editions):
    inventory = json.loads(path.read_bytes())
    groups = {tuple(group["pass_key"]): group for group in inventory["passes"]}
    selected = inventory["proposed_calibration_qa_pairs"]
    keys = [tuple(pair["pass_key"]) for pair in selected]
    if len(keys) != 3 or len(set(keys)) != 3 or HELD_OUT_PASSES.intersection(keys):
        raise ValueError("Shortlist requires three distinct development passes")
    patches = {}
    for pair, key in zip(selected, keys, strict=True):
        group = groups[key]
        original = group["mapped_grd"]
        alias = group["catalogue"]["verified_cog_alias_online"].removesuffix(".SAFE")
        if (group["published_split"] != "train" or group["mapping"] != "exact"
                or not group["catalogue"]["original_online"]
                or pass_key(original) != key or pass_key(alias) != key):
            raise ValueError("Expected an exact verified development product pair")
        displacement = None
        if original in editions:
            alias, displacement = verified_reprocessed_alias(editions[original], original)
        if sorted(p["label"] for p in pair["patches"]) != [0, 1]:
            raise ValueError("Expected one positive and one negative per pass")
        for item in pair["patches"]:
            patch, label = item["patch"], item["label"]
            category = "rfi" if label else "no_rfi_annotated"
            if (patch in patches or patch in group["outside_crop_bounds"]
                    or patch not in group["marine_patches"][category]):
                raise ValueError("Shortlist contains a duplicate or ineligible patch")
            patches[patch] = (group["source_slc"], original, alias, key, label, displacement)
    return patches, inventory["inputs"]["train_labels.tar.zst"]["sha256"]


def read_cached_crop(target, patch, original, alias, grid):
    filename = target / f"{patch}.tif"
    record = target / f"{patch}.json"
    if not filename.exists() or not record.exists():
        return None
    if filename.stat().st_size > MAX_RESPONSE or record.stat().st_size > 32768:
        raise ValueError("Cached crop or provenance record is too large")
    body = filename.read_bytes()
    info = json.loads(record.read_bytes())
    request_hash = hashlib.sha256(json.dumps(process_payload(original, grid)).encode()).hexdigest()
    sources = {name for name, _ in accepted_sources(original, alias)}
    if (hashlib.sha256(body).hexdigest() != info["raster_sha256"]
            or info["request_sha256"] != request_hash or info["label_product"] != original
            or info["returned_product"] not in sources):
        raise ValueError("Cached crop or request checksum does not match")
    return body, info


def contrast(db, valid, marked, surrounding):
    inner, outer = db[marked & valid], db[surrounding & valid]
    record = {"marked_pixels": int(inner.size), "nearby_unmarked_pixels": int(outer.size)}
    if min(inner.size, outer.size) >= 100:
        differences = np.quantile(inner, (0.5, 0.9)) - np.quantile(outer, (0.5, 0.9))
        record.update(zip(("median_db_gap", "p90_db_gap"), differences.tolist(), strict=True))
    return record


def preview_panel(db, valid, low, high, factor):
    h, w = (n // factor for n in db.shape)
    shape = (h, factor, w, factor)
    window = np.s_[:h * factor, :w * factor]
    counts = valid[window].reshape(shape).sum(axis=(1, 3))
    sums = np.where(valid[window], db[window], 0).reshape(shape).sum(axis=(1, 3))
    level = np.clip((sums / np.maximum(counts, 1) - low) / max(high - low, 0.01), 0, 1)
    grey = np.rint(255 * level).astype(np.uint8)
    rgb = np.repeat(grey[..., None], 3, axis=-1)
    rgb[counts == 0] = (35, 29, 45)
    return rgb


def audit_crop(body, label_mask, residual, grid, preview):
    bands, paired, covered, counts = read_crop(body, grid)
    if not covered.any():
        raise ValueError("Calibrated crop has no provider coverage")
    tiles = tile_totals(paired, covered, label_mask, 2)
    h, w = (n - n % 2 for n in paired.shape)
    kept = np.zeros_like(paired)
    if tiles["kept_tiles"]:
        kept[:h, :w] = complete_token_mask(paired[:h, :w], 2)
    nearby = dilate(label_mask, 10) & ~label_mask
    factor = max(1, (max(paired.shape) + 679) // 680)
    rows = []
    measurements = {}
    for index, name in enumerate(("VV", "VH")):
        power = bands[..., index]
        measured = covered & (power > 0)
        db = np.zeros_like(power)
        db[measured] = 10 * np.log10(power[measured])
        measurements[name] = {
            "calibrated": contrast(db, measured, label_mask, nearby),
            "paired_2x2": contrast(db, kept, label_mask, nearby),
        }
        low, high = np.quantile(db[measured], (0.02, 0.98)) if measured.any() else (-40, 0)
        full = preview_panel(db, measured, low, high, factor)
        masked = preview_panel(db, kept, low, high, factor)
        outline = masked.copy()
        marked = label_mask[:outline.shape[0] * factor:factor, :outline.shape[1] * factor:factor]
        outline[dilate(marked, 1) & ~marked] = (50, 235, 190)
        gap = np.full((full.shape[0], 5, 3), 255, dtype=np.uint8)
        rows.append(np.concatenate((full, gap, masked, gap, outline), axis=1))
    sheet = np.concatenate((rows[0], np.full((5, rows[0].shape[1], 3), 255, dtype=np.uint8), rows[1]))
    with warnings.catch_warnings():
        warnings.simplefilter("ignore", NotGeoreferencedWarning)
        with rasterio.open(preview, "w", driver="PNG", height=sheet.shape[0], width=sheet.shape[1],
                           count=3, dtype="uint8") as raster:
            raster.write(sheet.transpose(2, 0, 1))
    return {
        **counts, "crop_shape": list(covered.shape), "mask_fit_max_error_metres": residual,
        "aligned_mask_pixels": int(label_mask.sum()), "covered_mask_pixels": int((label_mask & covered).sum()),
        "paired_2x2": tiles, "contrast_within_100m_of_mask": measurements,
    }


def rebuild(run, inventory, editions):
    selection, archive_hash = load_shortlist(inventory, editions)
    return rebuild_selected(run, selection, archive_hash)


def rebuild_selected(run, selection, archive_hash):
    started = time.monotonic()
    initial = check_run_budget(run, (len(selection) + 2) * MAX_RESPONSE, started)
    archive = run / "train_labels.tar.zst"
    with archive.open("rb") as file:
        if hashlib.file_digest(file, "sha256").hexdigest() != archive_hash:
            raise ValueError("Training label archive checksum mismatch")
    labels, masks = read_footprints(archive, set(selection))
    target = run / "maritime-shortlist"
    target.mkdir(exist_ok=True)
    client = None
    results = {}
    for patch, (scene, original, alias, key, label, displacement) in selection.items():
        check_run_budget(run, 2 * MAX_RESPONSE, started)
        sample, coords = labels[patch]
        record = {"pass_key": key, "label": label, "source_slc": scene}
        if displacement is not None:
            record["reprocessed_product_max_corner_difference_metres"] = displacement
        try:
            if sample.scene != scene or sample.label != label:
                raise ValueError("Shortlist disagrees with training archive")
            grid = footprint_grid(coords)
            annotation, residual = align_mask(masks[patch], coords, grid)
            if bool(annotation.any()) != bool(label):
                raise ValueError("Projected mask disagrees with archived label")
            payload = read_cached_crop(target, patch, original, alias, grid)
            if payload is None:
                if client is None:
                    client = ProcessClient()
                body, info = client.fetch(original, grid, verified_alias=alias)
                (target / f"{patch}.tif").write_bytes(body)
                (target / f"{patch}.json").write_text(json.dumps(info, indent=2) + "\n")
            else:
                body, info = payload
            record.update({**info, "new_request": payload is None})
            record.update(audit_crop(body, annotation, residual, grid, target / f"{patch}.png"))
        except urllib.error.HTTPError as error:
            record["error"] = f"Copernicus response HTTP {error.code}"
        except (ValueError, KeyError) as error:
            record["error"] = str(error)
        results[patch] = record
        outcome = record.get("error", "calibrated crop and QA preview ready")
        print(f"{patch}: {outcome}", file=sys.stderr, flush=True)
    return {"patches": results, "allocated_bytes_before": initial,
            "allocated_bytes_after": check_run_budget(run, 0, started),
            "elapsed_seconds": time.monotonic() - started,
            "peak_rss_bytes": resource.getrusage(resource.RUSAGE_SELF).ru_maxrss}


if __name__ == "__main__":
    run_directory, manifest, source_editions = map(Path, sys.argv[1:])
    print(json.dumps(rebuild(run_directory, manifest, json.loads(source_editions.read_bytes())), indent=2))
