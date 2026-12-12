"""Paired optical scoring on one predeclared, method-independent population."""

from collections import Counter
from dataclasses import dataclass
from fractions import Fraction

from assessment import Flag
from contracts import Acquisition, Grid, SourceLabel as L
from groups import FLOORS, MARITIME

TARGETS = {"ml": (Flag.CLOUD, Flag.SHADOW), "scl": (Flag.CLOUD, Flag.SHADOW), "cld": (Flag.CLOUD,)}
LABELS = {Flag.CLOUD: L.CLOUD, Flag.SHADOW: L.SHADOW}


@dataclass(frozen=True)
class Output:
    acquisition: Acquisition
    grid: Grid
    flags: tuple[Flag | None, ...]


@dataclass(frozen=True)
class CohortPatch:
    group: str
    acquisition: Acquisition
    grid: Grid
    labels: tuple[L | None, ...]
    eligible: tuple[bool, ...]
    outputs: dict[str, Output]


def _ratio(numerator, denominator):
    return Fraction(numerator, denominator) if denominator else None


def _mean(values):
    values = tuple(value for value in values if value is not None)
    return sum(values, Fraction()) / len(values) if values else None


@dataclass
class Confusion:
    tp: int
    fp: int
    fn: int
    tn: int
    unavailable_positive: int
    unavailable_negative: int

    @classmethod
    def from_counts(cls, counts, positive, target):
        return cls(counts[positive, target],
                   sum(n for (label, flag), n in counts.items() if label != positive and flag is target),
                   sum(n for (label, flag), n in counts.items() if label == positive and flag not in (target, None)),
                   sum(n for (label, flag), n in counts.items() if label != positive and flag not in (target, None)),
                   counts[positive, None],
                   sum(n for (label, flag), n in counts.items() if label != positive and flag is None))

    def metrics(self):
        missed = self.fn + self.unavailable_positive
        return {"recall": _ratio(self.tp, self.tp + missed),
                "precision": _ratio(self.tp, self.tp + self.fp),
                "f1": _ratio(2 * self.tp, 2 * self.tp + self.fp + missed),
                "iou": _ratio(self.tp, self.tp + self.fp + missed)}


@dataclass
class TargetScore:
    groups: dict[str, Confusion]
    pooled: Confusion
    macro_recall: Fraction | None


@dataclass
class MethodScore:
    targets: dict[Flag, TargetScore]
    availability: tuple[int, int]
    availability_by_group_and_class: dict[str, dict[L, tuple[int, int]]]
    clear_water_false_flags: dict[str, dict[str, Fraction | None]]
    clear_water_macro: dict[str, Fraction | None]
    clear_water_pooled: dict[str, Fraction | None]


@dataclass
class Comparison:
    outcome: str
    methods: dict[str, MethodScore]
    support: dict[str, dict[L, tuple[int, int]]]
    exclusions: dict[str, int]
    comparators: dict[Flag, str]
    paired: dict[Flag, dict[str, Fraction]]
    gains: dict[Flag, Fraction]


def _flags(patch, method):
    output = patch.outputs.get(method)
    if (output is None or output.acquisition.identity != patch.acquisition.identity
            or output.grid != patch.grid or len(output.flags) != patch.grid.size):
        return (None,) * patch.grid.size
    accepted = {Flag.CLEAR, *TARGETS[method]}
    return tuple(flag if isinstance(flag, Flag) and flag in accepted else None for flag in output.flags)


def _water_rate(counts, flags):
    return _ratio(sum(counts[L.CLEAR_WATER, flag] for flag in flags),
                  sum(n for (label, _), n in counts.items() if label is L.CLEAR_WATER))


def _method(counts, targets):
    pooled = sum(counts.values(), Counter())
    availability = {
        group: {
            label: (sum(n for (actual, flag), n in rows.items() if actual is label and flag is not None),
                    sum(n for (actual, _), n in rows.items() if actual is label))
            for label in MARITIME
        }
        for group, rows in counts.items()
    }
    per_target = {}
    water = {flag.value: (flag,) for flag in targets}
    if len(targets) > 1:
        water["combined"] = targets
    water_group = {group: {label: _water_rate(rows, flags) for label, flags in water.items()}
                   for group, rows in counts.items()}
    for target in targets:
        positive = LABELS[target]
        groups = {group: Confusion.from_counts(rows, positive, target) for group, rows in counts.items()}
        per_target[target] = TargetScore(groups, Confusion.from_counts(pooled, positive, target),
                                       _mean(group.metrics()["recall"] for group in groups.values()))
    return MethodScore(
        per_target, (sum(n for (_, flag), n in pooled.items() if flag is not None), pooled.total()),
        availability, water_group,
        {label: _mean(row[label] for row in water_group.values()) for label in water},
        {label: _water_rate(pooled, flags) for label, flags in water.items()},
    )


def score(patches):
    observed, eligible = {}, {}
    counts = {method: {} for method in TARGETS}
    unknown = Counter()
    seen = set()
    acquisition_groups = {}
    for patch in patches:
        grid, group = patch.grid, patch.group
        if not group or len(patch.labels) != grid.size or len(patch.eligible) != grid.size:
            raise ValueError("Reference population must align with the common grid")
        identity = patch.acquisition.identity
        if acquisition_groups.setdefault(identity, group) != group:
            raise ValueError("One acquisition cannot contribute to multiple scoring groups")
        predictions = {method: _flags(patch, method) for method in TARGETS}
        labels = observed.setdefault(group, Counter())
        selected = eligible.setdefault(group, Counter())
        per_method = {method: rows.setdefault(group, Counter()) for method, rows in counts.items()}
        for i, (label, use) in enumerate(zip(patch.labels, patch.eligible, strict=True)):
            if (label not in (*MARITIME, None) or type(use) is not bool or (use and label is None)):
                raise ValueError("Invalid reference eligibility")
            if label is None:
                unknown[group] += 1
                continue
            pixel = (identity, grid.pixel_key(i))
            if pixel in seen:
                raise ValueError("Reference pixels must be deduplicated before scoring")
            seen.add(pixel)
            labels[label] += 1
            if use:
                selected[label] += 1
                for method, flags in predictions.items():
                    per_method[method][label, flags[i]] += 1

    methods = {method: _method(counts[method], targets) for method, targets in TARGETS.items()}
    support = {group: {label: (eligible[group][label], count[label]) for label in MARITIME}
               for group, count in observed.items()}
    excluded = {group: unknown[group] + observed[group].total() - eligible[group].total() for group in observed}
    _, group_floor, pixel_floor, classes = FLOORS["test"]
    enough = all(sum(group[label] >= pixel_floor for group in eligible.values()) >= group_floor
                 for label in classes)
    complete = all(ready == total for ready, total in (method.availability for method in methods.values()))
    if not enough or not complete:
        return Comparison("insufficient_evidence", methods, support, excluded, {}, {}, {})

    ml, scl, cld = (methods[name] for name in ("ml", "scl", "cld"))
    cloud_method = "cld" if cld.targets[Flag.CLOUD].macro_recall > scl.targets[Flag.CLOUD].macro_recall else "scl"
    comparators = {Flag.CLOUD: cloud_method, Flag.SHADOW: "scl"}
    gains, paired = {}, {}
    for target, name in comparators.items():
        ours, base = ml.targets[target], methods[name].targets[target]
        gains[target] = ours.macro_recall - base.macro_recall
        paired[target] = {group: value.metrics()["recall"] - base.groups[group].metrics()["recall"]
                          for group, value in ours.groups.items() if value.metrics()["recall"] is not None}
    false_flags = ml.clear_water_macro["combined"]
    false_pass = false_flags <= Fraction(5, 100) and false_flags - scl.clear_water_macro["combined"] <= Fraction(2, 100)
    gain_pass = all(gain >= -Fraction(5, 100) for gain in gains.values()) and any(
        gain >= Fraction(10, 100) and 2 * sum(delta > 0 for delta in paired[target].values()) > len(paired[target])
        for target, gain in gains.items()
    )
    outcome = "improvement" if false_pass and gain_pass else "no_meaningful_gain"
    return Comparison(outcome, methods, support, excluded, comparators, paired, gains)
