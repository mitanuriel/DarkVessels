"""Numerical fixture contract; asset decoding and model constants are opt-in later."""

from dataclasses import dataclass
from math import floor, isfinite

from contracts import Grid


@dataclass(frozen=True)
class Band:
    name: str
    scale: float
    offset: float
    centre: float
    spread: float


@dataclass(frozen=True)
class InputContract:
    version: str
    bands: tuple[Band, ...]
    multiple: int
    units: str

    def __post_init__(self):
        names = tuple(band.name for band in self.bands)
        if (not self.version or "B09" not in names or len(set(names)) != len(names)
                or self.units not in ("DN", "REFLECTANCE") or type(self.multiple) is not int
                or self.multiple <= 0):
            raise ValueError("Invalid optical contract")
        for band in self.bands:
            if (band.scale <= 0 or band.spread <= 0
                    or not all(isfinite(x) for x in (band.scale, band.offset, band.centre, band.spread))
                    or (self.units == "REFLECTANCE" and (band.scale != 1 or band.offset != 0))):
                raise ValueError("Invalid or repeated reflectance conversion")


@dataclass(frozen=True)
class Raster:
    grid: Grid
    bands: tuple[str, ...]
    units: str
    pixels: tuple[tuple[float, ...], ...]
    valid: tuple[bool, ...]


@dataclass(frozen=True)
class Prepared:
    grid: Grid
    version: str
    width: int
    height: int
    pixels: tuple[tuple[float, ...], ...]
    valid: tuple[bool, ...]
    padding: tuple[bool, ...]


def nearest(source, target, values):
    """Sample source cells at target pixel centres in the same CRS."""
    if source.crs != target.crs or len(values) != source.size:
        raise ValueError("Categorical resampling needs co-projected grids and matching data")
    result = []
    for row in range(target.height):
        y = target.north - (row + .5) * target.metres
        sy = floor((source.north - y) / source.metres)
        for column in range(target.width):
            x = target.west + (column + .5) * target.metres
            sx = floor((x - source.west) / source.metres)
            inside = 0 <= sy < source.height and 0 <= sx < source.width
            result.append(values[sy * source.width + sx] if inside else None)
    return tuple(result)


def prepare(raster, contract):
    if (raster.bands != tuple(band.name for band in contract.bands) or raster.units != contract.units
            or len(raster.pixels) != raster.grid.size or len(raster.valid) != raster.grid.size
            or any(type(valid) is not bool for valid in raster.valid) or not any(raster.valid)
            or any(len(pixel) != len(contract.bands) for pixel in raster.pixels)):
        raise ValueError("Invalid optical bands, units, shape or valid-data mask")
    width = raster.grid.width + (-raster.grid.width % contract.multiple)
    height = raster.grid.height + (-raster.grid.height % contract.multiple)
    zero = (0.,) * len(contract.bands)
    pixels, valid, padding = [], [], []
    for row in range(height):
        for column in range(width):
            padded = row >= raster.grid.height or column >= raster.grid.width
            index = row * raster.grid.width + column
            usable = not padded and raster.valid[index]
            pixel = zero
            if usable:
                pixel = tuple(((value * band.scale + band.offset) - band.centre) / band.spread
                              for value, band in zip(raster.pixels[index], contract.bands, strict=True))
                if not all(isfinite(value) for value in pixel):
                    raise ValueError("Non-finite reflectance on a valid pixel")
            pixels.append(pixel)
            valid.append(usable)
            padding.append(padded)
    return Prepared(raster.grid, contract.version, width, height, tuple(pixels), tuple(valid), tuple(padding))
