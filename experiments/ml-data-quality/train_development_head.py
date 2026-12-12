"""Fit and check a linear RFI head on a frozen, development-only pass split."""

import hashlib
import json
import resource
import sys
import time
from pathlib import Path

import numpy as np

from audit_vh_zeros import pooled_embedding
from experiment import binary_metrics
from maritime_inventory import HELD_OUT_PASSES, pass_key
from raster_probe import MODEL_REVISION, calibrated_db, complete_token_mask, load_encoder
from rebuild_opensar import check_run_budget, footprint_grid, read_crop, read_footprints, source_times
from rebuild_shortlist import read_cached_crop


def sha256(path):
    with path.open("rb") as file:
        return hashlib.file_digest(file, "sha256").hexdigest()


def validate_development_split(protocol):
    if {tuple(key) for key in protocol["sealed_test_passes"]} != HELD_OUT_PASSES:
        raise ValueError("The sealed test passes differ from the recorded holdout")
    seen = set()
    seen_patches = set()
    for role, minimum_passes in (("train", 2), ("validation", 1)):
        items = protocol[role]
        keys = {tuple(item["pass_key"]) for item in items}
        patches = {item["patch"] for item in items}
        if (len(keys) < minimum_passes or keys & (seen | HELD_OUT_PASSES)
                or len(patches) != len(items) or patches & seen_patches):
            raise ValueError("Development split shares a pass or repeats a patch")
        for key in keys:
            if {item["label"] for item in items if tuple(item["pass_key"]) == key} != {0, 1}:
                raise ValueError("Each development pass requires both label classes")
        seen.update(keys)
        seen_patches.update(patches)
    return seen_patches


def fit_linear(features, labels, penalty):
    centre = features.mean(axis=0)
    deviation = features.std(axis=0)
    scale = np.where(deviation > 1e-8, deviation, 1.0)
    standard = (features - centre) / scale
    intercept = float(labels.mean())
    # Solve in sample space, which is smaller than the 128-dimensional embedding space.
    dual = np.linalg.solve(standard @ standard.T + penalty * np.eye(len(features)), labels - intercept)
    return {"centre": centre, "scale": scale, "coefficients": standard.T @ dual, "intercept": intercept}


def linear_scores(head, features):
    return np.clip((features - head["centre"]) / head["scale"] @ head["coefficients"] + head["intercept"], 0, 1)


def validation_result(head, features, labels, thresholds):
    scores = linear_scores(head, features)
    options = []
    for threshold in thresholds:
        decisions = (scores >= threshold).astype(int).tolist()
        metrics = binary_metrics(labels, decisions)
        options.append({"threshold": threshold, "metrics": metrics, "predictions": decisions})
    selected = max(options, key=lambda a: (a["metrics"]["f1"] or 0, -abs(a["threshold"] - 0.5), -a["threshold"]))
    return {"scores": scores.tolist(), "selection": selected, "threshold_search": options}


def encoder_hash(model):
    import torch

    digest = hashlib.sha256()
    for name, value in model.state_dict().items():
        digest.update(name.encode())
        digest.update(value.detach().cpu().contiguous().reshape(-1).view(torch.uint8).numpy().tobytes())
    return digest.hexdigest()


def describe_patch(item, group, sample, coords, model, target):
    original = group["mapped_grd"]
    alias = group["catalogue"]["verified_cog_alias_online"].removesuffix(".SAFE")
    if (group["published_split"] != "train" or group["mapping"] != "exact"
            or sample.scene != group["source_slc"] or sample.label != item["label"]
            or item["patch"] in group["outside_crop_bounds"]
            or sample.patch not in group["marine_patches"]["rfi" if sample.label else "no_rfi_annotated"]
            or pass_key(sample.scene) != tuple(item["pass_key"])):
        raise ValueError("Development split disagrees with the verified label inventory")
    grid = footprint_grid(coords)
    payload = read_cached_crop(target, item["patch"], original, alias, grid)
    if payload is None or payload[1]["raster_sha256"] != item["raster_sha256"]:
        raise ValueError("Verified local calibrated crop is unavailable")
    return describe_calibrated_crop(payload[0], grid, model, original)


def describe_calibrated_crop(body, grid, model, original):
    powers, paired, _, coverage = read_crop(body, grid)
    if coverage["provider_valid_pixels"] != coverage["footprint_pixels"]:
        raise ValueError("A qualified crop must have full provider coverage")
    db = calibrated_db(powers, paired, "linear_power")
    h, w = (n - n % 2 for n in paired.shape)
    usable = complete_token_mask(paired[:h, :w], 2)
    selected = db[:h, :w][usable].astype(np.float64)
    backscatter = np.concatenate((selected.mean(axis=0), selected.std(axis=0)))
    started = time.monotonic()
    timestamp = source_times(original)[0].isoformat()
    embedding, tokens, windows = pooled_embedding(model, db, paired, timestamp, 2)
    repeated, repeated_tokens, _ = pooled_embedding(model, db, paired, timestamp, 2)
    if (tokens != repeated_tokens or tokens * 4 != selected.shape[0]
            or not np.allclose(embedding, repeated, rtol=1e-5, atol=1e-6)):
        raise ValueError("Embedding or paired tile census failed repeatability")
    return embedding, backscatter, {
        "kept_tiles": tokens, "kept_pixel_fraction": float(selected.shape[0] / coverage["footprint_pixels"]),
        "windows": windows, "two_inference_passes_seconds": time.monotonic() - started,
        "repeat_max_abs_difference": float(np.max(np.abs(repeated - embedding))),
    }


def train(run, inventory_path, protocol_path, run_manifest_path):
    started = time.monotonic()
    before_bytes = check_run_budget(run, 16 * 1024**2, started)
    protocol = json.loads(protocol_path.read_bytes())
    eligible = validate_development_split(protocol)
    inventory = json.loads(inventory_path.read_bytes())
    groups = {tuple(group["pass_key"]): group for group in inventory["passes"]}
    archive = run / "train_labels.tar.zst"
    if sha256(archive) != inventory["inputs"][archive.name]["sha256"]:
        raise ValueError("Development archive checksum does not match")
    labels, _ = read_footprints(archive, eligible)
    pinned = json.loads(run_manifest_path.read_bytes())["artefacts"]["model"]
    if pinned["revision"] != MODEL_REVISION or any(sha256(run / name) != spec["sha256"] for name, spec in pinned["files"].items()):
        raise ValueError("Installed encoder artefacts differ from the pinned revision")
    model = load_encoder(run)
    initial_encoder = encoder_hash(model)
    embeddings, statistics, outcomes = {}, {}, {}
    for role in ("train", "validation"):
        for item in protocol[role]:
            patch = item["patch"]
            sample, coords = labels[patch]
            features, simple, record = describe_patch(item, groups[tuple(item["pass_key"])], sample, coords,
                                                       model, run / "maritime-shortlist")
            embeddings[patch], statistics[patch], outcomes[patch] = features, simple, record
            check_run_budget(run, 16 * 1024**2, started)
            print(f"{role} {patch}: encoding verified", file=sys.stderr, flush=True)

    targets = np.array([item["label"] for item in protocol["train"]], dtype=np.float64)
    validation_labels = [item["label"] for item in protocol["validation"]]
    fit_started = time.monotonic()
    results = {}
    heads = {}
    for name, features in (("frozen_encoder_head", embeddings), ("backscatter_baseline", statistics)):
        train_features = np.stack([features[item["patch"]] for item in protocol["train"]])
        validation = np.stack([features[item["patch"]] for item in protocol["validation"]])
        head = fit_linear(train_features, targets, protocol["ridge_penalty"])
        results[name] = validation_result(head, validation, validation_labels, protocol["threshold_grid"])
        heads[name] = {key: value.tolist() if isinstance(value, np.ndarray) else value for key, value in head.items()}
    majority = int(targets.mean() > 0.5)
    majority_predictions = [majority] * len(validation_labels)
    results["training_majority_baseline"] = {"predictions": majority_predictions,
                                             "metrics": binary_metrics(validation_labels, majority_predictions)}
    if encoder_hash(model) != initial_encoder:
        raise ValueError("Encoder weights changed during the development pilot")
    fitted_seconds = time.monotonic() - fit_started
    artifact = run / "rfi-development-head-v1.json"
    artifact.write_text(json.dumps({"protocol_sha256": sha256(protocol_path), "heads": heads}, indent=2) + "\n")
    return {"scope": "Development pipeline pilot. The test passes stayed sealed.",
            "protocol_sha256": sha256(protocol_path), "checkpoint_revision": MODEL_REVISION,
            "encoder_state_sha256_before_and_after": initial_encoder, "head_artifact_sha256": sha256(artifact),
            "validation_expected_in_protocol_order": validation_labels, "validation_results": results,
            "patch_diagnostics": outcomes, "fit_and_validation_seconds": fitted_seconds,
            "elapsed_seconds": time.monotonic() - started,
            "peak_rss_bytes": resource.getrusage(resource.RUSAGE_SELF).ru_maxrss,
            "allocated_bytes_before": before_bytes, "allocated_bytes_after": check_run_budget(run, 0, started)}


if __name__ == "__main__":
    print(json.dumps(train(*map(Path, sys.argv[1:])), indent=2))
