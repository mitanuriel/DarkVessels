"""Score the same eligible held-out crops with the two frozen methods."""

import json
import resource
import sys
import time
from collections import defaultdict
from pathlib import Path

import numpy as np

from acquire_heldout import evaluation_passes
from experiment import binary_metrics
from maritime_inventory import pass_key
from raster_probe import MODEL_REVISION, load_encoder
from rebuild_opensar import check_run_budget, footprint_grid, read_footprints
from rebuild_shortlist import read_cached_crop
from train_development_head import describe_calibrated_crop, encoder_hash, linear_scores, sha256


def supported_crops(crops, minimum):
    groups = defaultdict(list)
    for crop in crops:
        if "excluded" not in crop:
            groups[tuple(crop["pass_key"])].append(crop)
    return {key: items for key, items in groups.items()
            if all(sum(crop["label"] == label for crop in items) >= minimum for label in (0, 1))}


def score_group(rows):
    labels = [r["label"] for r in rows]
    methods = {}
    for name in rows[0]["predictions"]:
        predicted = [r["predictions"][name] for r in rows]
        metrics = binary_metrics(labels, predicted)
        metrics["false_positive_rate"] = (metrics["fp"] / metrics["negative_support"]
                                          if metrics["negative_support"] else None)
        methods[name] = {"metrics": metrics,
                         "false_positive_patches": [r["patch"] for r in rows if r["label"] == 0 and r["predictions"][name] == 1],
                         "missed_positive_patches": [r["patch"] for r in rows if r["label"] == 1 and r["predictions"][name] == 0]}
    retention = {}
    for label in (0, 1):
        values = [r["kept_pixel_fraction"] for r in rows if r["label"] == label]
        retention[str(label)] = {"min": min(values), "max": max(values)}
    return {"methods": methods, "paired_pixel_fraction_by_class": retention}


def score(run, protocol_path, addendum_path, development_path, acquired_path):
    started = time.monotonic()
    beginning = check_run_budget(run, 16 * 1024**2, started)
    protocol, addendum = evaluation_passes(protocol_path, addendum_path, development_path)
    acquired = json.loads(acquired_path.read_bytes())
    if acquired["protocol_sha256"] != sha256(protocol_path) or acquired["addendum_sha256"] != sha256(addendum_path):
        raise ValueError("Crops were acquired under a different protocol")
    eligible = supported_crops(acquired["crops"], protocol["min_crops_per_class_per_pass"])
    minimum_passes = protocol["min_independent_passes"]
    result = {"protocol_sha256": acquired["protocol_sha256"], "addendum_sha256": acquired["addendum_sha256"],
              "allocated_before_bytes": beginning, "feature_exclusions": {}, "scores_produced": False}
    if len(eligible) < minimum_passes:
        return {**result, "decision": "Insufficient independent support after calibrated input checks"}

    artifact = run / "rfi-development-head-v1.json"
    if (sha256(artifact) != protocol["fitted_artifact_sha256"] or protocol["encoder_revision"] != MODEL_REVISION
            or any(sha256(run / name) != spec["sha256"] for name, spec in protocol["encoder_files"].items())):
        raise ValueError("Fitted models differ from the frozen versions")
    heads = json.loads(artifact.read_bytes())["heads"]
    model = load_encoder(run)
    initial_encoder = encoder_hash(model)
    if initial_encoder != protocol["encoder_state_sha256"]:
        raise ValueError("In-memory encoder differs from the frozen version")
    archive_specs = {"test_labels.tar.zst": protocol["test_label_archive"],
                     "train_labels.tar.zst": addendum["additional_label_archive"]}
    annotations = {}
    archive_patches = defaultdict(set)
    for crops in eligible.values():
        for crop in crops:
            archive_patches[crop["archive"]].add(crop["patch"])
    for name, patches in archive_patches.items():
        if sha256(run / name) != archive_specs[name]["sha256"]:
            raise ValueError("Held-out labels differ from the frozen input")
        labels, _ = read_footprints(run / name, patches)
        annotations.update(labels)

    rows = []
    features = {}
    target = run / "maritime-heldout"
    for key, crops in eligible.items():
        for crop in crops:
            patch = crop["patch"]
            sample, coords = annotations[patch]
            if sample.label != crop["label"] or pass_key(sample.scene) != key or pass_key(crop["original"]) != key:
                raise ValueError("Acquired crop differs from the frozen held-out sample")
            grid = footprint_grid(coords)
            payload = read_cached_crop(target, patch, crop["original"], crop["verified_alias"], grid)
            if payload is None or payload[1]["raster_sha256"] != crop["raster_sha256"]:
                raise ValueError("Verified local calibrated crop is unavailable")
            try:
                embedding, baseline, info = describe_calibrated_crop(payload[0], grid, model, crop["original"])
                if not np.isfinite(embedding).all() or not np.isfinite(baseline).all():
                    raise ValueError("Nonfinite frozen features")
            except ValueError as error:
                result["feature_exclusions"][patch] = str(error)
                continue
            features[patch] = {"frozen_encoder_head": embedding, "backscatter_baseline": baseline}
            rows.append({"patch": patch, "pass_key": key, "label": sample.label, **info})
            check_run_budget(run, 16 * 1024**2, started)
            print(f"{patch}: verified frozen features", file=sys.stderr, flush=True)
    groups = supported_crops(rows, protocol["min_crops_per_class_per_pass"])
    if len(groups) < minimum_passes:
        return {**result, "decision": "Insufficient independent support after finite-feature checks"}

    included = [row for group in groups.values() for row in group]
    for row in included:
        predictions = {"majority_reference": protocol["majority_reference_prediction"]}
        for name, threshold in protocol["thresholds"].items():
            value = float(linear_scores(heads[name], features[row["patch"]][name]))
            predictions[name] = int(value >= threshold)
        row["predictions"] = predictions
    if encoder_hash(model) != initial_encoder or sha256(artifact) != protocol["fitted_artifact_sha256"]:
        raise ValueError("Frozen model changed during evaluation")
    scored_ids = {row["patch"] for row in included}
    return {**result, "scores_produced": True, "scored_patches": len(included), "thresholds": protocol["thresholds"],
            "pooled": score_group(included), "by_pass": {key[1]: score_group(group) for key, group in groups.items()},
            "scored_raster_sha256": {crop["patch"]: crop["raster_sha256"] for crops in eligible.values() for crop in crops
                                      if crop["patch"] in scored_ids},
            "max_encoder_repeat_abs_difference": max(row["repeat_max_abs_difference"] for row in included),
            "encoder_state_sha256": initial_encoder, "fitted_artifact_sha256": sha256(artifact),
            "elapsed_seconds": time.monotonic() - started, "peak_rss_bytes": resource.getrusage(resource.RUSAGE_SELF).ru_maxrss,
            "allocated_after_bytes": check_run_budget(run, 0, started)}


if __name__ == "__main__":
    print(json.dumps(score(*map(Path, sys.argv[1:])), indent=2))
