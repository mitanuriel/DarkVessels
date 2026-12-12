"""Prediction-independent split and support auditing."""

from collections import Counter
from dataclasses import dataclass
from itertools import combinations

from contracts import Grid, SourceLabel as L

DEVELOPMENT = (L.CLEAR, L.THICK, L.THIN, L.SHADOW)
MARITIME = (L.CLOUD, L.SHADOW, L.CLEAR_WATER)
FLOORS = {
    "train": (12, 6, 256, DEVELOPMENT),
    "validation": (8, 5, 128, DEVELOPMENT),
    "test": (0, 5, 50, MARITIME),
}


@dataclass(frozen=True)
class Patch:
    patch_id: str
    split: str
    pass_id: str
    roi_cluster: str
    aliases: tuple[str, ...]
    grid: Grid
    labels: tuple[L | None, ...]


@dataclass
class GroupSupport:
    split: str
    group: str
    counts: Counter


@dataclass
class Audit:
    groups: tuple[GroupSupport, ...]
    shortfalls: tuple[str, ...]


def _overlaps(a, b):
    return (a.crs == b.crs
            and max(a.west, b.west) < min(a.west + a.width * a.metres, b.west + b.width * b.metres)
            and max(a.north - a.height * a.metres, b.north - b.height * b.metres) < min(a.north, b.north))


def _counts(patches):
    pixels = {}
    for patch in patches:
        for index, label in enumerate(patch.labels):
            if label is None:
                continue
            key = (patch.pass_id, patch.grid.pixel_key(index))
            if pixels.setdefault(key, label) is not label:
                raise ValueError("Conflicting labels at the same acquisition pixel")
    return Counter(pixels.values())


def audit_groups(patches):
    """Use vetted canonical pass and global ROI keys, plus same-CRS overlaps."""
    patches = sorted(patches, key=lambda patch: patch.patch_id)
    parent = {patch.patch_id: patch.patch_id for patch in patches}

    def root(name):
        while parent[name] != name:
            name = parent[name]
        return name

    if len(parent) != len(patches):
        raise ValueError("Duplicate patch identity")
    alias_passes = {}
    for patch in patches:
        if (not all(isinstance(value, str) and value.strip()
                    for value in (patch.patch_id, patch.pass_id, patch.roi_cluster, *patch.aliases))
                or not patch.aliases or len(patch.labels) != patch.grid.size):
            raise ValueError("Incomplete grouping metadata")
        classes = FLOORS.get(patch.split, (0, 0, 0, tuple(L)))[3]
        if (patch.split not in (*FLOORS, "debug")
                or any(label is not None and label not in classes for label in patch.labels)):
            raise ValueError("Unsupported split or class")
        for alias in patch.aliases:
            if alias_passes.setdefault(alias, patch.pass_id) != patch.pass_id:
                raise ValueError("Possible leakage: one acquisition alias names different canonical passes")
    for a, b in combinations(patches, 2):
        if (a.pass_id == b.pass_id or a.roi_cluster == b.roi_cluster
                or set(a.aliases).intersection(b.aliases) or _overlaps(a.grid, b.grid)):
            parent[root(b.patch_id)] = root(a.patch_id)

    components = {}
    for patch in patches:
        components.setdefault(root(patch.patch_id), []).append(patch)
    supports = []
    for group, members in sorted(components.items()):
        splits = {patch.split for patch in members}
        if len(splits) != 1:
            raise ValueError("Acquisition, ROI or debug leakage between splits")
        split = splits.pop()
        if split != "debug":
            supports.append(GroupSupport(split, group, _counts(members)))

    shortfalls = []
    for split, (minimum, per_class, pixels, classes) in FLOORS.items():
        local = [group for group in supports if group.split == split and group.counts]
        if len(local) < minimum:
            shortfalls.append(f"{split} groups {len(local)} < {minimum}")
        for label in classes:
            count = sum(group.counts[label] >= pixels for group in local)
            if count < per_class:
                shortfalls.append(f"{split}:{label.value} groups {count} < {per_class}")
    return Audit(tuple(supports), tuple(shortfalls))
