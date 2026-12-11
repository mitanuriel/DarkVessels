"""Reproduce the local OpenSAR label census and two-pair GRD metadata check."""

import json
import sys
from collections import Counter, defaultdict
from pathlib import Path

from experiment import validate_splits
from opensar import audit_grd, read_labels


DEBUG_PATCHES = ("DB_OPENSAR_RFI_180", "DB_OPENSAR_RFI_219")


def summary(samples):
    scenes = defaultdict(Counter)
    for sample in samples:
        scenes[sample.scene][sample.label] += 1
    counts = Counter(sample.label for sample in samples)
    return {
        "scene_count": len(scenes), "positive": counts[1], "negative": counts[0],
        "scene_class_counts": sorted([counts[1], counts[0]] for counts in scenes.values()),
    }


def audit(run):
    development = read_labels(run / "val_labels.tar.zst")
    test = read_labels(run / "test_labels.tar.zst")
    debug_scenes = {sample.scene for sample in development if sample.patch in DEBUG_PATCHES}
    remaining = sorted({sample.scene for sample in development} - debug_scenes)
    if not debug_scenes or not remaining:
        raise ValueError("No potential separation between development and validation groups")
    validation_scene = remaining[-1]
    split = {
        "train": [sample for sample in development if sample.scene != validation_scene],
        "validation": [sample for sample in development if sample.scene == validation_scene],
        "test": test,
    }
    validate_splits(split, debug_scenes)
    return {
        "published_development": summary(development),
        "published_test": summary(test),
        "candidate_groups_only": {name: summary(samples) for name, samples in split.items()},
        "grd_audit": audit_grd(run / "val_patches.tar.zst", DEBUG_PATCHES),
    }


if __name__ == "__main__":
    print(json.dumps(audit(Path(sys.argv[1])), indent=2))
