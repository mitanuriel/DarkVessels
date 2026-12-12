"""Rank and rebuild alternative positive patches on two maritime development passes."""

import hashlib
import json
import sys
import time
from pathlib import Path

from rasterio.features import geometry_mask
from rasterio.transform import from_origin
from rasterio.warp import transform_geom

from offshore_screen import read_mask
from rebuild_opensar import STEP, check_run_budget, footprint_grid, read_footprints
from rebuild_shortlist import load_shortlist, rebuild_selected


REPLACEMENT_LIMITS = {("S1A", "038521"): 4, ("S1A", "030873"): 11}


def footprint_coverage(grid, product_geometry):
    epsg, bbox, width, height, patch = grid
    transform = from_origin(bbox[0], bbox[3], STEP, STEP)
    product = transform_geom("EPSG:4326", f"EPSG:{epsg}", product_geometry)
    patch_mask = geometry_mask([patch], (height, width), transform, invert=True)
    product_mask = geometry_mask([product], (height, width), transform, invert=True)
    return int((patch_mask & product_mask).sum()), int(patch_mask.sum())


def choose_replacements(run, inventory_path, editions, product_metadata):
    prior, archive_hash = load_shortlist(inventory_path, editions)
    products = {data[3]: data for data in prior.values()}
    groups = {tuple(group["pass_key"]): group for group in json.loads(inventory_path.read_bytes())["passes"]}
    eligible = {
        key: [patch for patch in groups[key]["marine_patches"]["rfi"]
              if patch not in prior and patch not in groups[key]["outside_crop_bounds"]]
        for key in REPLACEMENT_LIMITS
    }
    archive = run / "train_labels.tar.zst"
    with archive.open("rb") as file:
        if hashlib.file_digest(file, "sha256").hexdigest() != archive_hash:
            raise ValueError("Training label archive checksum mismatch")
    labels, masks = read_footprints(archive, {patch for patches in eligible.values() for patch in patches})
    selection = {}
    screening = []
    for key, limit in REPLACEMENT_LIMITS.items():
        scene, original, alias, _, _, displacement = products[key]
        product = product_metadata[alias]
        if product["Name"] != alias + ".SAFE" or not product["Online"]:
            raise ValueError("Catalogue footprint is for a different product")
        ranked = []
        for patch in eligible[key]:
            sample, coords = labels[patch]
            if sample.scene != scene or sample.label != 1:
                raise ValueError("Replacement annotation disagrees with the development inventory")
            covered, pixels = footprint_coverage(footprint_grid(coords), product["GeoFootprint"])
            if pixels and covered == pixels:
                mask = read_mask(masks[patch])
                ranked.append((float(mask.mean()), patch))
        ranked.sort(key=lambda result: (-result[0], result[1]))
        for _, patch in ranked[:limit]:
            selection[patch] = (scene, original, alias, key, 1, displacement)
        screening.append({"pass_key": key, "eligible_positives": len(eligible[key]),
                          "full_catalogue_footprint": len(ranked),
                          "ranked_by_label_area": [patch for _, patch in ranked]})
    return selection, archive_hash, screening


if __name__ == "__main__":
    run, inventory, editions_path, baltic_path = map(Path, sys.argv[1:])
    check_run_budget(run, 1024**2, time.monotonic())
    editions = json.loads(editions_path.read_bytes())
    baltic_evidence = json.loads(baltic_path.read_bytes())
    baltic = baltic_evidence.get("baltic_catalogue_product", baltic_evidence)
    ireland, = (edition["process_cog"] for edition in editions.values())
    metadata = {row["Name"].removesuffix(".SAFE"): row for row in (baltic, ireland)}
    selected, archive_hash, screening = choose_replacements(run, inventory, editions, metadata)
    print(json.dumps({"screening": screening, **rebuild_selected(run, selected, archive_hash)}, indent=2))
