"""Provider mappings and exact development-validation threshold selection."""

from dataclasses import dataclass
from fractions import Fraction
from math import floor

from assessment import Flag
from contracts import Acquisition, Grid, SourceLabel as L, reference

SCL_CLOUD = {8, 9, 10}
CLOUD_LABELS = {L.THICK, L.THIN}
VALIDATION_LABELS = CLOUD_LABELS | {L.CLEAR, L.SHADOW}


def scl_flag(value):
    if type(value) is not int or not 2 <= value <= 11:
        return None
    if value in SCL_CLOUD:
        return Flag.CLOUD
    return Flag.SHADOW if value == 3 else Flag.CLEAR


def _valid_cld(value):
    return type(value) in (int, float) and 0 <= value <= 100


def cld_flag(value, threshold):
    if type(threshold) is not int or not 0 <= threshold <= 100:
        raise ValueError("CLD threshold must be an integer percent from 0 to 100")
    if not _valid_cld(value):
        return None
    return Flag.CLOUD if value >= threshold else Flag.CLEAR


@dataclass(frozen=True)
class Validation:
    group: str
    split: str
    reference_source: Acquisition
    provider_source: Acquisition
    reference_grid: Grid
    provider_grid: Grid
    labels: tuple[L | None, ...]
    cld: tuple[float | None, ...]


@dataclass(frozen=True)
class Counts:
    group: str
    cloud_tp: int
    cloud_total: int
    noncloud_fp: int
    noncloud_total: int


@dataclass(frozen=True)
class Candidate:
    threshold: int
    recall: Fraction
    false_flag: Fraction
    objective: Fraction
    groups: tuple[Counts, ...]


@dataclass(frozen=True)
class Selection:
    winner: Candidate
    candidates: tuple[Candidate, ...]


def _mean(values):
    return sum(values, Fraction()) / len(values)


def select_cld(rows):
    histograms = {}
    populations = set()
    acquisition_groups = {}
    for row in rows:
        if row.split != "validation" or not row.group:
            raise ValueError("Only declared validation groups may select CLD")
        reference(row.reference_source, row.provider_source, row.reference_grid, row.provider_grid)
        identity = row.reference_source.identity
        if acquisition_groups.setdefault(identity, row.group) != row.group:
            raise ValueError("One acquisition cannot contribute to multiple validation groups")
        grid = row.reference_grid
        if len(row.labels) != grid.size or len(row.cld) != grid.size:
            raise ValueError("CLD population and grid do not align")
        cloud, other = histograms.setdefault(row.group, ([0] * 101, [0] * 101))
        for index, (label, value) in enumerate(zip(row.labels, row.cld, strict=True)):
            if label is None:
                continue
            if label not in VALIDATION_LABELS or not _valid_cld(value):
                raise ValueError("Invalid reference or unavailable required validation coverage")
            key = (identity, grid.pixel_key(index))
            if key in populations:
                raise ValueError("Duplicate validation pixel")
            populations.add(key)
            (cloud if label in CLOUD_LABELS else other)[floor(value)] += 1
    if not (any(sum(cloud) for cloud, _ in histograms.values())
            and any(sum(other) for _, other in histograms.values())):
        raise ValueError("CLD selection requires both cloud and non-cloud support")

    candidates = []
    for threshold in range(101):
        groups = tuple(Counts(group, sum(cloud[threshold:]), sum(cloud),
                              sum(other[threshold:]), sum(other))
                       for group, (cloud, other) in sorted(histograms.items()))
        recall = _mean([Fraction(count.cloud_tp, count.cloud_total)
                        for count in groups if count.cloud_total])
        false_flag = _mean([Fraction(count.noncloud_fp, count.noncloud_total)
                           for count in groups if count.noncloud_total])
        candidates.append(Candidate(threshold, recall, false_flag, (recall + 1 - false_flag) / 2, groups))
    winner = max(candidates, key=lambda score: (score.objective, -score.false_flag, score.threshold))
    return Selection(winner, tuple(candidates))
