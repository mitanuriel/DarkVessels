"""Offline contracts for the local Sentinel-1 RFI experiment."""

from dataclasses import dataclass
from math import isfinite, log10
from typing import Iterable


DISK_CAP = 5_000_000_000
FREE_RESERVE = 25 * 1024**3
RAM_CAP = 4 * 1024**3
TIME_CAP = 30 * 60


def check_resources(used_bytes, planned_bytes, free_bytes, resident_bytes=0, elapsed=0):
    if min(used_bytes, planned_bytes, free_bytes, resident_bytes, elapsed) < 0:
        raise ValueError("Invalid resource observation")
    if used_bytes + planned_bytes > DISK_CAP or free_bytes - planned_bytes < FREE_RESERVE:
        raise ValueError("Disk allowance or free-volume reserve would be exceeded")
    if resident_bytes >= RAM_CAP or elapsed >= TIME_CAP:
        raise ValueError("Memory or time allowance reached")


def parse_binary_label(raw_label):
    """Accept explicit binary labels from the vetted dataset vocabulary."""
    labels = {"0": 0, "1": 1, "false": 0, "true": 1, "no": 0, "yes": 1}
    try:
        return labels[raw_label.strip().casefold()]
    except (AttributeError, KeyError) as error:
        raise ValueError("Missing or unsupported RFI label") from error


@dataclass(frozen=True)
class Sample:
    scene: str
    patch: str
    label: int

    def __post_init__(self):
        if not self.scene.strip() or not self.patch.strip() or self.label not in (0, 1):
            raise ValueError("Sample requires an original scene, patch and binary label")


def validate_splits(splits, debug_scenes=()):
    if set(splits) != {"train", "validation", "test"}:
        raise ValueError("All three evaluation splits are required")
    seen = set()
    for name in ("train", "validation", "test"):
        samples = splits[name]
        scenes = {sample.scene for sample in samples}
        if seen & scenes or (name == "test" and scenes & set(debug_scenes)):
            raise ValueError("Scene leakage across splits or from debugging")
        if {sample.label for sample in samples} != {0, 1}:
            raise ValueError("Each split requires both classes")
        seen.update(scenes)


def validate_contract(bands, unit, raster_shape, mask_shape):
    if tuple(bands) != ("VV", "VH") or unit not in {"linear_power", "dB"}:
        raise ValueError("Expected ordered VV/VH and documented numerical units")
    if len(raster_shape) != 3 or raster_shape != (*mask_shape, 2):
        raise ValueError("Raster and mask shapes do not match")
    if len(mask_shape) != 2 or min(mask_shape) <= 0:
        raise ValueError("Raster must have positive height and width")


def to_db(value, unit):
    if not isfinite(value):
        raise ValueError("Backscatter must be finite")
    if unit == "dB":
        return float(value)
    if unit == "linear_power" and value > 0:
        return 10 * log10(value)
    raise ValueError("Expected positive linear power or finite dB")


def assessment(score, threshold, model_version, unavailable_reason="invalid_or_unavailable"):
    if not isfinite(threshold) or not 0 <= threshold <= 1:
        raise ValueError("Decision threshold must be a probability")
    if score is None or not isfinite(score) or not 0 <= score <= 1:
        return {
            "status": "assessment_unavailable",
            "model_version": model_version,
            "reason": unavailable_reason,
        }
    return {
        "status": "potential_rfi" if score >= threshold else "no_rfi_flagged",
        "model_version": model_version,
    }


def binary_metrics(expected: Iterable[int], predicted: Iterable[int]):
    counts = {(0, 0): 0, (0, 1): 0, (1, 0): 0, (1, 1): 0}
    for label, prediction in zip(expected, predicted, strict=True):
        if (label, prediction) not in counts:
            raise ValueError("Metrics require paired binary labels and predictions")
        counts[label, prediction] += 1
    tn, fp, fn, tp = counts.values()
    return {
        "tn": tn, "fp": fp, "fn": fn, "tp": tp,
        "negative_support": tn + fp, "positive_support": fn + tp,
        "precision": tp / (tp + fp) if tp + fp else None,
        "recall": tp / (tp + fn) if tp + fn else None,
        "f1": 2 * tp / (2 * tp + fp + fn) if tp + fp + fn else None,
    }
