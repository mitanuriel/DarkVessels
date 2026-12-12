"""Rebuild a bounded set of positive and negative patches from a new development pass."""

import hashlib
import json
import math
import sys
from pathlib import Path

from maritime_inventory import HELD_OUT_PASSES, pass_key
from offshore_screen import read_mask
from rebuild_opensar import align_mask, footprint_grid, read_footprints
from rebuild_replacements import footprint_coverage
from rebuild_shortlist import rebuild_selected


def prepare_pass(run, inventory, catalogue):
    original, = (row for row in catalogue["products"] if not row["Name"].endswith("_COG.SAFE"))
    cog, = (row for row in catalogue["products"] if row["Name"].endswith("_COG.SAFE"))
    product, alias = (row["Name"].removesuffix(".SAFE") for row in (original, cog))
    key = pass_key(product)
    used = {tuple(pair["pass_key"]) for pair in inventory["proposed_calibration_qa_pairs"]}
    if key in HELD_OUT_PASSES or key in used or pass_key(alias) != key:
        raise ValueError("Expected a new development pass outside the holdout")
    group, = (g for g in inventory["passes"] if g["mapped_grd"] == product)
    identity = group["catalogue"]
    geometry = cog["GeoFootprint"]
    digest = hashlib.sha256(json.dumps(geometry, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    if (group["published_split"] != "train" or group["mapping"] != "exact"
            or not original["Online"] or not cog["Online"]
            or cog["Name"] != identity["verified_cog_alias_online"]
            or geometry != original["GeoFootprint"] or digest != identity["matching_footprint_sha256"]
            or cog["ContentDate"] != original["ContentDate"]
            or cog["ContentDate"] != identity["matching_content_date_utc"]):
        raise ValueError("Catalogue data do not match the recorded development product")

    archive = run / "train_labels.tar.zst"
    archive_hash = inventory["inputs"][archive.name]["sha256"]
    with archive.open("rb") as file:
        if hashlib.file_digest(file, "sha256").hexdigest() != archive_hash:
            raise ValueError("Training label archive checksum mismatch")
    eligible = {patch for ids in group["marine_patches"].values() for patch in ids} - group["outside_crop_bounds"].keys()
    labels, masks = read_footprints(archive, eligible)
    fully_covered = {0: {}, 1: {}}
    excluded = {}
    for patch, (sample, coordinates) in labels.items():
        if sample.scene != group["source_slc"]:
            raise ValueError("Label has a different acquisition from the inventory")
        grid = footprint_grid(coordinates)
        checked, pixels = footprint_coverage(grid, geometry)
        if pixels and checked == pixels:
            try:
                annotation, _ = align_mask(masks[patch], coordinates, grid)
                if bool(annotation.any()) != bool(sample.label):
                    raise ValueError("Projected mask disagrees with archived label")
            except ValueError as error:
                excluded[patch] = str(error)
                continue
            centre = tuple(sum(axis) / len(axis) for axis in coordinates[:2])
            fully_covered[sample.label][patch] = centre

    positives = sorted(fully_covered[1], key=lambda patch: (-read_mask(masks[patch]).mean(), patch))[:4]
    remaining = fully_covered[0].copy()
    negatives = []
    for patch in positives:
        if not remaining:
            break
        closest = min(remaining, key=lambda p: (math.dist(fully_covered[1][patch], remaining[p]), p))
        negatives.append(closest)
        del remaining[closest]
    if not positives or not negatives:
        raise ValueError("Full catalogue coverage is unavailable for both classes")
    candidates = {patch: (labels[patch][0].scene, product, alias, key, labels[patch][0].label, None)
                  for patch in (*positives, *negatives)}
    screening = {"pass_key": key, "eligible_patches": len(eligible),
                 "fully_covered_positives": len(fully_covered[1]), "fully_covered_negatives": len(fully_covered[0]),
                 "excluded_annotation_checks": dict(sorted(excluded.items())),
                 "ranked_positives": positives, "nearby_negative_controls": negatives}
    return candidates, archive_hash, screening


if __name__ == "__main__":
    run, inventory_file, catalogue_file = map(Path, sys.argv[1:])
    inventory = json.loads(inventory_file.read_bytes())
    evidence = json.loads(catalogue_file.read_bytes())
    catalogue = evidence.get("catalogue", evidence)
    selected, archive_hash, screening = prepare_pass(run, inventory, catalogue)
    print(json.dumps({"screening": screening, **rebuild_selected(run, selected, archive_hash)}, indent=2))
