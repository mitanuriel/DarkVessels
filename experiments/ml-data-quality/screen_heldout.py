"""Count held-out maritime candidates against the frozen evaluation protocol."""

import csv
import json
import sys
import time
from collections import defaultdict
from pathlib import Path

from maritime_inventory import HELD_OUT_PASSES, footprint_is_marine, load_map, match_grd, pass_key, rasterize_scene
from opensar import read_labels
from rebuild_opensar import align_mask, check_run_budget, footprint_grid, read_footprints
from train_development_head import sha256


def qualifying_passes(rows, min_per_class):
    return [row for row in rows if all(len(row["eligible"][str(label)]) >= min_per_class for label in (0, 1))]


def screen_pass(scene, entries, masks, land, ocean, mapping):
    grid, water = rasterize_scene(entries, land, ocean)
    product, kind = match_grd(scene, mapping)
    if product and pass_key(product) != pass_key(scene):
        raise ValueError("Mapped GRD has a different acquisition from the held-out annotation")
    total, marine = {"0": 0, "1": 0}, {"0": 0, "1": 0}
    eligible, excluded = {"0": [], "1": []}, {}
    for sample, coords in sorted(entries, key=lambda a: int(a[0].patch.rsplit("_", 1)[1])):
        label = str(sample.label)
        total[label] += 1
        if not footprint_is_marine(coords, grid, water):
            continue
        marine[label] += 1
        try:
            crop = footprint_grid(coords)
            mask, _ = align_mask(masks[sample.patch], coords, crop)
            if bool(mask.any()) != bool(sample.label):
                raise ValueError("Projected mask disagrees with archived label")
            if kind != "exact":
                raise ValueError("No exact SLC-to-GRD mapping")
        except ValueError as error:
            excluded[sample.patch] = str(error)
            continue
        eligible[label].append(sample.patch)
    return {"pass_key": pass_key(scene), "source_slc": scene, "mapped_grd": product, "mapping": kind,
            "published_counts": total, "water_only_counts": marine, "eligible": eligible,
            "excluded_water_only": excluded}


def screen(run, protocol_path):
    started = time.monotonic()
    beginning = check_run_budget(run, 1024**2, started)
    protocol = json.loads(protocol_path.read_bytes())
    if {tuple(key) for key in protocol["held_out_passes"]} != HELD_OUT_PASSES:
        raise ValueError("Protocol holdout differs from the original sealed pass list")
    pinned = {**protocol["source_inputs"], "test_labels.tar.zst": protocol["test_label_archive"]}
    if any(sha256(run / name) != spec["sha256"] for name, spec in pinned.items()):
        raise ValueError("One or more frozen data inputs failed checksum verification")
    archive = run / "test_labels.tar.zst"
    labels = {sample.patch: sample for sample in read_labels(archive)}
    annotations, masks = read_footprints(archive, set(labels))
    if labels != {patch: sample for patch, (sample, _) in annotations.items()}:
        raise ValueError("Held-out label archive failed annotation identity verification")
    grouped = defaultdict(list)
    for sample, coords in annotations.values():
        grouped[sample.scene].append((sample, coords))
    keys = [pass_key(scene) for scene in grouped]
    if set(keys) != HELD_OUT_PASSES or len(keys) != len(HELD_OUT_PASSES):
        raise ValueError("Expected the three frozen held-out passes in the label archive")

    land = load_map(run / "ne_10m_land_v5.1.1.geojson")
    ocean = load_map(run / "ne_10m_ocean_v5.1.1.geojson")
    with (run / "opensar_scene_mapping.csv").open(newline="") as file:
        mapping = {row["slc"]: row["grd"] for row in csv.DictReader(file, delimiter=";")}
    rows = []
    for scene, entries in sorted(grouped.items()):
        rows.append(screen_pass(scene, entries, masks, land, ocean, mapping))
        check_run_budget(run, 1024**2, started)
    supporting = qualifying_passes(rows, protocol["min_crops_per_class_per_pass"])
    return {"protocol_sha256": sha256(protocol_path), "pass_results": rows,
            "passes_with_minimum_metadata_support": [row["pass_key"] for row in supporting],
            "can_proceed_to_catalogue_check": len(supporting) >= protocol["min_independent_passes"],
            "test_label_archive_opened": True, "test_imagery_requested": False,
            "allocated_bytes_before": beginning, "allocated_bytes_after": check_run_budget(run, 0, started),
            "elapsed_seconds": time.monotonic() - started}


if __name__ == "__main__":
    print(json.dumps(screen(*map(Path, sys.argv[1:])), indent=2))
