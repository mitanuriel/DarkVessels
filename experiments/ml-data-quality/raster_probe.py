"""Numerical Sentinel-1 input validation and isolated frozen encoder inference."""

import os
import time
from datetime import datetime

import numpy as np

from experiment import validate_contract


MODEL_REVISION = "e1f693ae2a7d5b57871a978e9d09e22d05206747"
PATCH_SIZE = 8
PIXEL_METRES = 10
EMBEDDING_SIZE = 128


def calibrated_db(bands, valid, unit):
    validate_contract(("VV", "VH"), unit, bands.shape, valid.shape)
    if valid.dtype != np.bool_ or not valid.any():
        raise ValueError("Expected a non-empty Boolean validity mask")
    values = bands[valid]
    if not np.isfinite(values).all():
        raise ValueError("Invalid numerical values in valid pixels")
    if unit == "linear_power" and np.any(values <= 0):
        raise ValueError("Linear power must be positive in valid pixels")
    converted = np.zeros_like(bands, dtype=np.float32)
    converted[valid] = 10 * np.log10(values) if unit == "linear_power" else values
    return converted


def complete_token_mask(valid, patch_size):
    rows, cols = valid.shape
    if rows % patch_size or cols % patch_size:
        raise ValueError("Raster size must be divisible by the encoder patch size")
    blocks = valid.reshape(rows // patch_size, patch_size, cols // patch_size, patch_size)
    usable = blocks.all(axis=(1, 3))
    if not usable.any():
        raise ValueError("No complete valid encoder token")
    return usable.repeat(patch_size, axis=0).repeat(patch_size, axis=1)


def read_copernicus(body):
    from rasterio.io import MemoryFile

    with MemoryFile(body) as memory, memory.open() as raster:
        if (
            raster.driver != "GTiff" or raster.dtypes != ("float32",) * 3
            or raster.shape != (48, 48) or raster.crs is None or raster.crs.to_epsg() != 32632
            or raster.res != (PIXEL_METRES, PIXEL_METRES)
        ):
            raise ValueError("Unexpected Copernicus raster type, extent or CRS")
        vv, vh, data_mask = raster.read()
        if not np.isin(data_mask, (0.0, 1.0)).all():
            raise ValueError("Provider validity mask is not binary")
        return np.stack((vv, vh), axis=-1), data_mask == 1


def load_encoder(checkpoint):
    # Keep weights-only loading even if a future package release changes its defaults.
    os.environ["TORCH_FORCE_WEIGHTS_ONLY_LOAD"] = "1"
    import torch
    from olmoearth_pretrain_minimal import load_model_from_path

    torch.manual_seed(42)
    torch.set_num_threads(2)
    return load_model_from_path(checkpoint).to("cpu").eval().requires_grad_(False)


def prepare_sample(db, usable, acquired_at):
    import torch
    from olmoearth_pretrain_minimal import NormalizerV1_2
    from olmoearth_pretrain_minimal.olmoearth_pretrain_v1.utils.constants import Modality
    from olmoearth_pretrain_minimal.olmoearth_pretrain_v1.utils.datatypes import (
        MaskedOlmoEarthSample, MaskValue,
    )

    data = NormalizerV1_2().normalize(Modality.SENTINEL1, db[None, :, :, None, :])
    data[:, ~usable, :, :] = 0
    time_value = datetime.fromisoformat(acquired_at)
    if time_value.utcoffset() is None or time_value.utcoffset().total_seconds() != 0:
        raise ValueError("An explicit UTC acquisition time is required")
    timestamps = torch.tensor([[[time_value.day, time_value.month - 1, time_value.year]]])
    mask = np.where(usable, MaskValue.ONLINE_ENCODER.value, MaskValue.MISSING.value)
    return MaskedOlmoEarthSample(
        timestamps=timestamps,
        sentinel1=torch.from_numpy(data.astype(np.float32)),
        sentinel1_mask=torch.from_numpy(mask[None, :, :, None]),
    )


def encode_valid_tokens(model, sample, patch_size):
    import torch
    from olmoearth_pretrain_minimal.olmoearth_pretrain_v1.utils.datatypes import MaskValue

    with torch.inference_mode():
        outputs = model.encoder(sample, patch_size=patch_size, input_res=PIXEL_METRES)
        tokens = outputs["tokens_and_masks"]
        if tokens.sentinel1.shape[-2] != 1:
            raise ValueError("Expected one Sentinel-1 band set")
        vectors = tokens.sentinel1[..., 0, :][
            tokens.sentinel1_mask == MaskValue.ONLINE_ENCODER.value
        ].numpy()
    if not vectors.size or vectors.shape[-1] != EMBEDDING_SIZE or not np.isfinite(vectors).all():
        raise ValueError("Encoder did not produce the expected finite token embeddings")
    return vectors


def repeated_embedding(model, bands, validity, acquired_at):
    started = time.monotonic()
    usable = complete_token_mask(validity, PATCH_SIZE)
    sample = prepare_sample(calibrated_db(bands, validity, "linear_power"), usable, acquired_at)
    preprocess_seconds = time.monotonic() - started

    def encode():
        return encode_valid_tokens(model, sample, PATCH_SIZE).mean(axis=0)

    started = time.monotonic()
    first = encode()
    first_seconds = time.monotonic() - started
    started = time.monotonic()
    second = encode()
    second_seconds = time.monotonic() - started
    if not np.allclose(first, second, atol=1e-6, rtol=1e-5):
        raise ValueError("Repeated embeddings exceeded the frozen tolerance")
    return {
        "embedding_shape": list(first.shape), "valid_pixels": int(validity.sum()),
        "retained_pixels": int(usable.sum()), "preprocessing_seconds": preprocess_seconds,
        "inference_seconds": [first_seconds, second_seconds],
        "repeat_max_abs_difference": float(np.max(np.abs(first - second))),
    }
