"""Audit censoring in the two cached development crops and test encoder input options."""

import hashlib
import json
import resource
import sys
import time
from pathlib import Path

import numpy as np

from raster_probe import (
    EMBEDDING_SIZE, calibrated_db, complete_token_mask, encode_valid_tokens, load_encoder,
    prepare_sample,
)
from rebuild_opensar import (
    PILOT_GRD, PILOT_PATCHES, align_mask, check_run_budget, footprint_grid, read_crop,
    read_footprints, source_times,
)


REFERENCE_FLOOR_POWER = 1e-10
WINDOW = 64


def floor_db(bands, covered):
    """Ai2's numerical floor for a diagnostic run, with coverage kept separate."""
    values = bands[covered]
    if not values.size or not np.isfinite(values).all() or np.any(values < 0):
        raise ValueError("Floor requires finite non-negative covered power")
    db = np.zeros_like(bands, dtype=np.float32)
    db[covered] = 10 * np.log10(np.maximum(values, REFERENCE_FLOOR_POWER))
    return db


def tile_totals(valid, covered, labelled, size):
    height, width = (length // size for length in valid.shape)

    def tiles(mask):
        return mask[:height * size, :width * size].reshape(height, size, width, size)

    kept = tiles(valid).all(axis=(1, 3))
    available = tiles(covered).all(axis=(1, 3))
    marked = tiles(labelled).any(axis=(1, 3))
    return {
        "kept_tiles": int(kept.sum()), "covered_tiles": int(available.sum()),
        "kept_marked_tiles": int((kept & marked).sum()),
        "covered_marked_tiles": int((available & marked).sum()),
    }


def pooled_embedding(model, db, eligible, acquired_at, patch_size):
    total = np.zeros(EMBEDDING_SIZE, dtype=np.float64)
    count = 0
    windows = 0
    height, width = eligible.shape
    height -= height % patch_size
    width -= width % patch_size
    for row in range(0, height, WINDOW):
        for col in range(0, width, WINDOW):
            region = (slice(row, min(row + WINDOW, height)), slice(col, min(col + WINDOW, width)))
            valid = eligible[region]
            blocks = valid.reshape(
                valid.shape[0] // patch_size, patch_size, valid.shape[1] // patch_size, patch_size
            )
            if not blocks.all(axis=(1, 3)).any():
                continue
            usable = complete_token_mask(valid, patch_size)
            tokens = encode_valid_tokens(model, prepare_sample(db[region], usable, acquired_at), patch_size)
            total += tokens.sum(axis=0, dtype=np.float64)
            count += tokens.shape[0]
            windows += 1
    if not count:
        raise ValueError("No complete tokens for this input rule")
    return total / count, count, windows


def visibility_checks(bands, covered, labelled):
    rows, cols = np.nonzero(labelled)
    if not rows.size:
        return {}
    top, bottom, left, right = rows.min(), rows.max() + 1, cols.min(), cols.max() + 1
    y, x = np.indices(covered.shape)
    width_span = right - left
    height_span = bottom - top
    areas = {
        "marked": labelled,
        "right": (y >= top) & (y < bottom) & (x >= right) & (x < right + width_span),
        "above": (y >= top - height_span // 2) & (y < top) & (x >= left) & (x < right),
        "below": (y >= bottom) & (y < bottom + height_span // 2) & (x >= left) & (x < right),
    }
    return {
        name: {
            "pixels": int((covered & area).sum()),
            "p90_linear_power": np.quantile(bands[covered & area], 0.9, axis=0).tolist(),
            "vh_zero_fraction": float(np.mean(bands[covered & area, 1] == 0)),
        }
        for name, area in areas.items() if (covered & area).any()
    }


def audit(run):
    started = time.monotonic()
    before_bytes = check_run_budget(run, 1024**2, started)
    development, masks = read_footprints(run / "val_labels.tar.zst", PILOT_PATCHES)
    acquired_at = source_times(PILOT_GRD)[0].isoformat()
    config = json.loads((run / "config.json").read_text())["model"]["encoder_config"]
    model = load_encoder(run)
    records = {}
    for patch in PILOT_PATCHES:
        sample, coordinates = development[patch]
        grid = footprint_grid(coordinates)
        path = run / f"{patch}_calibrated.tif"
        image = path.read_bytes()
        provenance = json.loads((run / f"{patch}_provider.json").read_text())
        digest = hashlib.sha256(image).hexdigest()
        if digest != provenance["raster_sha256"]:
            raise ValueError("Cached crop hash differs from the original pilot")
        bands, paired, covered, _ = read_crop(image, grid)
        label_mask, _ = align_mask(masks[patch], coordinates, grid)
        if np.any(bands[covered] < 0):
            raise ValueError("Unexpected negative value in covered linear power")
        paired_db = calibrated_db(bands, paired, "linear_power")
        floored_db = floor_db(bands, covered)
        policies = (
            ("paired_4", paired_db, paired, 4), ("paired_2", paired_db, paired, 2),
            ("reference_floor_2", floored_db, covered, 2),
        )
        diagnostics = {}
        vectors = {}
        for name, db, eligible, size in policies:
            st = time.monotonic()
            one, count, windows = pooled_embedding(model, db, eligible, acquired_at, size)
            first_seconds = time.monotonic() - st
            repeated, repeats_count, _ = pooled_embedding(model, db, eligible, acquired_at, size)
            stats = tile_totals(eligible, covered, label_mask, size)
            if count != repeats_count or count != stats["kept_tiles"]:
                raise ValueError("Independent tile census differs from the encoder token count")
            if not np.allclose(one, repeated, rtol=1e-5, atol=1e-6):
                raise ValueError("Development embedding failed repeatability tolerance")
            vectors[name] = one
            diagnostics[name] = {
                **stats, "windows": windows, "embedding_shape": list(one.shape),
                "first_seconds": first_seconds, "repeat_max_abs_difference": float(abs(one - repeated).max()),
            }
            check_run_budget(run, 1024**2, started)
        masked, floored = vectors["paired_2"], vectors["reference_floor_2"]
        record = {
            "label": sample.label, "raster_sha256": digest, "covered_pixels": int(covered.sum()),
            "vv_zeros": int(np.count_nonzero(covered & (bands[..., 0] == 0))),
            "vh_zeros": int(np.count_nonzero(covered & (bands[..., 1] == 0))),
            "strict_8": tile_totals(paired, covered, label_mask, 8),
            "policies": diagnostics,
            "floor_vs_mask_cosine": float(np.dot(masked, floored) / np.linalg.norm(masked) / np.linalg.norm(floored)),
            "visibility": visibility_checks(bands, covered, label_mask),
        }
        records[patch] = record

    usage = resource.getrusage(resource.RUSAGE_SELF)
    return {
        "scope": "Two cached development crops. No new imagery or test inputs.",
        "checkpoint_patch_range": [config["min_patch_size"], config["max_patch_size"]],
        "checkpoint_band_dropout_modalities": config["band_dropout_modalities"],
        "window_size": WINDOW, "reference_floor_linear_power": REFERENCE_FLOOR_POWER,
        "development_crops": records,
        "allocated_bytes_before": before_bytes, "allocated_bytes_after": check_run_budget(run, 1024**2, started),
        "peak_rss_bytes": usage.ru_maxrss, "elapsed_seconds": time.monotonic() - started,
    }


if __name__ == "__main__":
    print(json.dumps(audit(Path(sys.argv[1])), indent=2))
