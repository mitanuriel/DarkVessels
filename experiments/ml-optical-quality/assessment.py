"""Qualified, local assessment over a single grid and acquisition."""

from dataclasses import dataclass
from enum import Enum

from contracts import Acquisition, Grid


class Flag(Enum):
    CLEAR = "no_target"
    CLOUD = "cloud"
    SHADOW = "shadow"


@dataclass(frozen=True)
class Method:
    name: str
    preprocessing_version: str
    model_version: str | None
    rule: str
    targets: tuple[Flag, ...]


@dataclass(frozen=True)
class Assessment:
    acquisition: Acquisition
    grid: Grid
    method: Method
    status: str
    valid: tuple[bool, ...]
    assessed: tuple[bool, ...]
    cloud: tuple[bool | None, ...] | None
    shadow: tuple[bool | None, ...] | None
    reasons: tuple[str | None, ...]
    coverage: tuple[int, int]


def assess(acquisition, grid, valid, method, predictions):
    if len(valid) != grid.size or any(type(value) is not bool for value in valid):
        raise ValueError("An aligned boolean validity mask is required")
    if not method.targets or not set(method.targets) <= {Flag.CLOUD, Flag.SHADOW}:
        raise ValueError("Assessment targets must be specified")
    if (predictions is None or len(predictions) != grid.size
            or any(value is not None and value is not Flag.CLEAR
                   and value not in method.targets for value in predictions)):
        predictions = (None,) * grid.size
    assessed = tuple(valid_pixel and flag is not None
                     for valid_pixel, flag in zip(valid, predictions, strict=True))
    reasons = tuple(None if available else "output_unavailable" if valid_pixel else "invalid_data"
                    for valid_pixel, available in zip(valid, assessed, strict=True))

    def mask(target):
        if target not in method.targets:
            return None
        return tuple(flag is target if available else None
                     for flag, available in zip(predictions, assessed, strict=True))

    flags_present = any(available and flag in method.targets
                        for flag, available in zip(predictions, assessed, strict=True))
    status = "assessment_unavailable"
    if any(assessed):
        status = "potential_obscuration" if flags_present else "no_obscuration_flagged"
    return Assessment(acquisition, grid, method, status, tuple(valid), assessed, mask(Flag.CLOUD),
                      mask(Flag.SHADOW), reasons, (sum(assessed), sum(valid)))
