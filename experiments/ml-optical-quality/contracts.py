"""Provenance, spatial grid, and reference labels for optical fixtures."""

from dataclasses import dataclass
from datetime import datetime, timedelta
from enum import Enum
from math import isfinite


@dataclass(frozen=True)
class Acquisition:
    product_id: str
    spacecraft: str
    sensing_time: str
    processing_baseline: str
    record_id: str

    def __post_init__(self):
        fields = (self.product_id, self.spacecraft, self.sensing_time,
                  self.processing_baseline, self.record_id)
        if any(not isinstance(field, str) or not field.strip() for field in fields):
            raise ValueError("Incomplete acquisition provenance")
        if (self.spacecraft not in {"S2A", "S2B", "S2C"}
                or datetime.fromisoformat(self.sensing_time).utcoffset() != timedelta(0)):
            raise ValueError("Expected Sentinel-2 and an explicit UTC sensing time")

    @property
    def identity(self):
        return (self.product_id, self.spacecraft, datetime.fromisoformat(self.sensing_time),
                self.processing_baseline)


@dataclass(frozen=True)
class Grid:
    """North-up projected metre grid, with an upper-left pixel edge origin."""
    crs: str
    west: float
    north: float
    metres: float
    width: int
    height: int

    def __post_init__(self):
        if (type(self.width) is not int or type(self.height) is not int
                or not isinstance(self.crs, str) or not self.crs.strip()
                or min(self.width, self.height) < 1 or self.metres <= 0
                or not all(isfinite(value) for value in (self.west, self.north, self.metres))):
            raise ValueError("Invalid reference grid")

    @property
    def size(self):
        return self.width * self.height

    def pixel_key(self, index):
        row, column = divmod(index, self.width)
        return (self.crs, self.west + column * self.metres,
                self.north - row * self.metres, self.metres)


def reference(image, label, image_grid, label_grid):
    if image.identity != label.identity:
        raise ValueError("Reference and raster acquisition identities differ")
    if image_grid != label_grid:
        raise ValueError("Reference and raster grid differ")


class SourceLabel(Enum):
    CLEAR = "clear"
    THICK = "thick_cloud"
    THIN = "thin_cloud"
    CLOUD = "cloud"
    SHADOW = "shadow"
    CLEAR_WATER = "clear_water"


def eligible_labels(source, labels, validity, verified_clear_water=None):
    if source not in ("cloudsen12-high", "marida"):
        raise ValueError("Unsupported annotation source")
    if verified_clear_water is None:
        verified_clear_water = (False,) * len(labels)
    result = []
    development = {0: SourceLabel.CLEAR, 1: SourceLabel.THICK, 2: SourceLabel.THIN, 3: SourceLabel.SHADOW}
    maritime = {"cloud": SourceLabel.CLOUD, "cloud-shadow": SourceLabel.SHADOW}
    for label, valid, confirmed in zip(labels, validity, verified_clear_water, strict=True):
        if type(valid) is not bool or type(confirmed) is not bool:
            raise ValueError("Eligibility masks must use explicit booleans")
        if not valid:
            result.append(None)
        elif source == "marida":
            result.append(SourceLabel.CLEAR_WATER if label == "water" and confirmed else maritime.get(label))
        elif label is None or (type(label) is int and label == 99):
            result.append(None)
        elif type(label) is int and label in development:
            result.append(development[label])
        else:
            raise ValueError("Unsupported dense annotation value")
    return tuple(result)
