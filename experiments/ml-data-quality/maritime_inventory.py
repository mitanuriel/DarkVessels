"""Screen published development labels for ocean-only footprints and distinct passes."""

import csv
import hashlib
import json
import math
import sys
import time
from collections import Counter, defaultdict
from pathlib import Path

import numpy as np
from rasterio.features import bounds, geometry_mask
from rasterio.transform import from_origin
from rasterio.windows import Window, from_bounds, transform as window_transform

from offshore_screen import read_mask
from opensar import read_labels
from rebuild_opensar import check_run_budget, footprint_grid, read_footprints


# Absolute orbit IDs recorded in the earlier holdout census. No held-out file is read here.
HELD_OUT_PASSES = {("S1A", "031860"), ("S1A", "032570"), ("S1A", "039587")}


def pass_key(product):
    fields = product.removesuffix(".SAFE").removesuffix("_COG").split("_")
    if (len(fields) < 8 or fields[0] not in {"S1A", "S1B", "S1C", "S1D"}
            or len(fields[-3]) != 6 or not fields[-3].isdigit()):
        raise ValueError("Unsupported Sentinel-1 product name")
    return fields[0], fields[-3]


def load_map(path):
    features = json.loads(path.read_bytes())["features"]
    return [(bounds(feature["geometry"]), feature["geometry"]) for feature in features]


def rasterize_scene(footprints, land, ocean):
    west = min(min(coords[0]) for _, coords in footprints)
    east = max(max(coords[0]) for _, coords in footprints)
    south = min(min(coords[1]) for _, coords in footprints)
    north = max(max(coords[1]) for _, coords in footprints)
    if east - west > 12 or north - south > 12:
        raise ValueError("Scene extent is inconsistent with a Sentinel-1 slice")
    step = 0.001
    width = math.ceil((east - west) / step) + 2
    height = math.ceil((north - south) / step) + 2
    if height * width > 25_000_000:
        raise ValueError("Scene coastline raster exceeds the bounded allocation")
    grid = from_origin(west - step, north + step, step, step)

    def select(features, all_touched):
        matching = [geom for (a, b, c, d), geom in features
                    if a <= east + step and c >= west - step and b <= north + step and d >= south - step]
        if not matching:
            return np.zeros((height, width), dtype=bool)
        return geometry_mask(matching, (height, width), grid, invert=True, all_touched=all_touched)

    return grid, select(ocean, False) & ~select(land, True)


def footprint_is_marine(coords, grid, water):
    lon, lat, _, _ = coords
    area = from_bounds(min(lon), min(lat), max(lon), max(lat), grid)
    left = max(0, math.floor(area.col_off))
    top = max(0, math.floor(area.row_off))
    right = min(water.shape[1], math.ceil(area.col_off + area.width))
    bottom = min(water.shape[0], math.ceil(area.row_off + area.height))
    if left >= right or top >= bottom:
        raise ValueError("Footprint falls outside the scene coastline raster")
    polygon = list(zip(lon, lat, strict=True))
    shape = {"type": "Polygon", "coordinates": [polygon + [polygon[0]]]}
    win = Window(left, top, right - left, bottom - top)
    inside = geometry_mask([shape], (bottom - top, right - left), window_transform(win, grid),
                           invert=True, all_touched=True)
    return bool(inside.any() and water[top:bottom, left:right][inside].all())


def match_grd(slc, mapping):
    stem = slc.removesuffix(".SAFE")
    if stem in mapping:
        return mapping[stem], "exact"
    prefix = stem.rsplit("_", 1)[0]
    matches = {grd for key, grd in mapping.items() if key.rsplit("_", 1)[0] == prefix}
    if len(matches) == 1:
        return matches.pop(), "same acquisition prefix; SLC suffix differs"
    return None, "unresolved"


def audit_marine_masks(label_file, footprints, groups):
    patches = {patch for group in groups for ids in group["marine_patches"].values() for patch in ids}
    if not patches:
        return
    _, masks = read_footprints(label_file, patches)
    for group in groups:
        crop_limits = {}
        for ids in group["marine_patches"].values():
            for patch in ids:
                sample, coords = footprints[patch]
                if bool(read_mask(masks[patch]).any()) != bool(sample.label):
                    raise ValueError(f"Binary mask disagrees with XML label for {patch}")
                try:
                    footprint_grid(coords)
                except ValueError as error:
                    crop_limits[patch] = str(error)
        group["outside_crop_bounds"] = crop_limits


def audit(run):
    started = time.monotonic()
    initial_bytes = check_run_budget(run, 1024**2, started)
    land = load_map(run / "ne_10m_land_v5.1.1.geojson")
    ocean = load_map(run / "ne_10m_ocean_v5.1.1.geojson")
    with (run / "opensar_scene_mapping.csv").open(newline="") as file:
        mapping = {row["slc"]: row["grd"] for row in csv.DictReader(file, delimiter=";")}
    results = []
    seen = set()
    for split in ("train", "val"):
        label_file = run / f"{split}_labels.tar.zst"
        verified = {sample.patch: sample for sample in read_labels(label_file)}
        footprints, _ = read_footprints(label_file)
        if verified != {patch: sample for patch, (sample, _) in footprints.items()} or seen & verified.keys():
            raise ValueError("Annotation or patch identity mismatch")
        seen.update(verified)
        groups = defaultdict(list)
        split_results = []
        for sample, coords in footprints.values():
            if pass_key(sample.scene) in HELD_OUT_PASSES:
                raise ValueError("Development archive contains a held-out pass")
            groups[sample.scene].append((sample, coords))
        for source, entries in sorted(groups.items()):
            grid, water = rasterize_scene(entries, land, ocean)
            patches = {"rfi": [], "no_rfi_annotated": []}
            total = Counter()
            for sample, coords in entries:
                total[sample.label] += 1
                if footprint_is_marine(coords, grid, water):
                    key = "rfi" if sample.label else "no_rfi_annotated"
                    patches[key].append(sample.patch)
            product, mapping_kind = match_grd(source, mapping)
            if product is not None and pass_key(source) != pass_key(product):
                raise ValueError("Mapped GRD has a different pass from its SLC annotation")
            split_results.append({
                "published_split": split, "source_slc": source, "pass_key": list(pass_key(source)),
                "mapped_grd": product, "mapping": mapping_kind, "total_rfi": total[1],
                "total_no_rfi_annotated": total[0], "marine_patches": patches,
            })
            check_run_budget(run, 1024**2, started)
        audit_marine_masks(label_file, footprints, split_results)
        results.extend(split_results)
    with (run / "train_labels.tar.zst").open("rb") as file:
        training_labels_sha256 = hashlib.file_digest(file, "sha256").hexdigest()
    return {
        "read_archives": ["train_labels.tar.zst", "val_labels.tar.zst"],
        "training_labels_sha256": training_labels_sha256, "holdout_pass_keys": sorted(HELD_OUT_PASSES),
        "coastline_grid_degrees": 0.001, "scanned_patches": len(seen), "groups": results,
        "elapsed_seconds": time.monotonic() - started, "allocated_before_bytes": initial_bytes,
        "allocated_after_bytes": check_run_budget(run, 0, started),
    }


if __name__ == "__main__":
    print(json.dumps(audit(Path(sys.argv[1])), indent=2))
