"""Frozen spatial encoder boundary. The fixture projection broadcasts per token."""

from dataclasses import dataclass
from math import isfinite


@dataclass(frozen=True)
class Features:
    width: int
    height: int
    tokens: tuple[tuple[float, ...], ...]


def segment(sample, encoder, head, *, patch_size):
    if type(patch_size) is not int or patch_size < 1 or sample.width % patch_size or sample.height % patch_size:
        raise ValueError("Unsupported patch and padded shape")
    if encoder.training is not False or encoder.parameters_trainable is not False:
        raise ValueError("Encoder must be frozen and in evaluation mode")
    feature = encoder.encode(sample)
    if encoder.training is not False or encoder.parameters_trainable is not False:
        raise ValueError("Encoder must stay frozen and in evaluation mode")
    width, height = sample.width // patch_size, sample.height // patch_size
    if ((feature.width, feature.height) != (width, height) or len(feature.tokens) != width * height
            or not feature.tokens[0] or any(
                len(token) != len(feature.tokens[0]) or not all(isfinite(value) for value in token)
                for token in feature.tokens)):
        raise ValueError("Invalid spatial feature grid")
    logits = tuple(tuple(head(token)) for token in feature.tokens)
    if any(len(row) != 4 or not all(isfinite(value) for value in row) for row in logits):
        raise ValueError("Expected finite four-class logits")
    return tuple(
        logits[(row // patch_size) * width + column // patch_size]
        if sample.valid[row * sample.width + column] else None
        for row in range(sample.grid.height) for column in range(sample.grid.width)
    )
