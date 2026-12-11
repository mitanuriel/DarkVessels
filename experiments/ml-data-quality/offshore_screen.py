"""Screen cached development SLC patches for annotated offshore contrast."""

import json
import sys
import time
import warnings
from pathlib import Path

import numpy as np
from numpy.lib.stride_tricks import sliding_window_view
from rasterio.errors import NotGeoreferencedWarning
from rasterio.features import bounds, geometry_mask
from rasterio.io import MemoryFile
from rasterio.transform import from_bounds

from opensar import visit_archive
from rebuild_opensar import PILOT_PATCHES, check_run_budget, read_footprints


def dilate(mask, pad):
    width = 2 * pad + 1
    along_rows = sliding_window_view(np.pad(mask, ((pad, pad), (0, 0))), width, axis=0).any(-1)
    return sliding_window_view(np.pad(along_rows, ((0, 0), (pad, pad))), width, axis=1).any(-1)


def footprint_avoids_mapped_land(coords, land):
    lon, lat, _, _ = coords
    west, east, south, north = min(lon), max(lon), min(lat), max(lat)
    overlaps = [geom for (a, b, c, d), geom in land if a <= east and c >= west and b <= north and d >= south]
    if not overlaps:
        return True
    polygon = list(zip(lon, lat))
    ring = {"type": "Polygon", "coordinates": [polygon + [polygon[0]]]}
    shape = (max(8, round((north - south) / 0.001)), max(8, round((east - west) / 0.001)))
    grid = from_bounds(west, south, east, north, shape[1], shape[0])
    footprint = geometry_mask([ring], shape, grid, invert=True, all_touched=True)
    land_pixels = geometry_mask(overlaps, shape, grid, invert=True, all_touched=True)
    return bool(footprint.any() and not np.any(footprint & land_pixels))


def read_sar(body):
    with warnings.catch_warnings():
        warnings.simplefilter("ignore", NotGeoreferencedWarning)
        with MemoryFile(body) as memory, memory.open() as raster:
            data = raster.read(1)
    if not np.iscomplexobj(data):
        raise ValueError("Expected complex source SLC samples")
    return np.square(np.abs(data))


def read_mask(body):
    with warnings.catch_warnings():
        warnings.simplefilter("ignore", NotGeoreferencedWarning)
        with MemoryFile(body) as memory, memory.open() as raster:
            return raster.read(1) > 0


def mask_on_grid(mask, shape):
    if mask.shape == shape:
        return mask
    rows = np.minimum((np.arange(shape[0]) + 0.5) * mask.shape[0] / shape[0], mask.shape[0] - 1).astype(int)
    cols = np.minimum((np.arange(shape[1]) + 0.5) * mask.shape[1] / shape[1], mask.shape[1] - 1).astype(int)
    return mask[np.ix_(rows, cols)]


def source_contrast(power, mark):
    usable = np.isfinite(power) & (power > 0)
    outside = dilate(mark, max(8, round(min(power.shape) * 0.04))) & ~mark
    inside_values, outside_values = power[mark & usable], power[outside & usable]
    if min(inside_values.size, outside_values.size) < 100:
        raise ValueError("Too few covered SLC pixels in label or surrounding control")
    ratio = 10 * np.log10(np.quantile(inside_values, (0.5, 0.9)) /
                          np.quantile(outside_values, (0.5, 0.9)))
    return {"median_contrast_db": float(ratio[0]), "p90_contrast_db": float(ratio[1]),
            "inside_pixels": int(inside_values.size), "outside_pixels": int(outside_values.size),
            "slc_shape": list(power.shape)}


def run_screen(run):
    started = time.monotonic()
    before = check_run_budget(run, 16 * 1024**2, started)
    labels, _ = read_footprints(run / "val_labels.tar.zst")
    original_scene = labels[PILOT_PATCHES[0]][0].scene
    features = json.loads((run / "ne_10m_land_v5.1.1.geojson").read_bytes())["features"]
    land = [(bounds(feature["geometry"]), feature["geometry"]) for feature in features]
    eligible = {
        patch for patch, (sample, coords) in labels.items()
        if sample.label == 1 and sample.scene == original_scene and patch not in PILOT_PATCHES
        and footprint_avoids_mapped_land(coords, land)
    }
    if not eligible:
        raise ValueError("No unused positive offshore development patch on the mapped acquisition")
    _, raw_masks = read_footprints(run / "val_labels.tar.zst", eligible)
    masks = {patch: read_mask(body) for patch, body in raw_masks.items()}
    wanted = {f"{patch}_SLC_{band}.tiff": (patch, band) for patch in eligible for band in ("VV", "VH")}
    scores = {}
    seen = set()

    def screen(archive, member, name):
        if name.name not in wanted:
            return
        if name.parent.name != "patches" or member.size > 24 * 1024**2 or name.name in seen:
            raise ValueError("Unexpected size or duplicate SLC member")
        patch, band = wanted[name.name]
        power = read_sar(archive.extractfile(member).read())
        mark = mask_on_grid(masks[patch], power.shape)
        scores.setdefault(patch, {})[band] = source_contrast(power, mark)
        seen.add(name.name)
        return len(seen) == len(wanted)

    visit_archive(run / "val_patches.tar.zst", screen, max_expanded_bytes=5_000_000_000, max_members=1500)
    if seen != wanted.keys():
        raise ValueError("Selected SLC files were incomplete")
    ranked = sorted(scores, key=lambda patch: (
        max(s["median_contrast_db"] for s in scores[patch].values()),
        max(s["p90_contrast_db"] for s in scores[patch].values()),
    ), reverse=True)
    return {"scanned_candidates": len(ranked), "ranked": [{"patch": p, **scores[p]} for p in ranked],
            "allocated_before_bytes": before, "elapsed_seconds": time.monotonic() - started}


if __name__ == "__main__":
    print(json.dumps(run_screen(Path(sys.argv[1])), indent=2))
