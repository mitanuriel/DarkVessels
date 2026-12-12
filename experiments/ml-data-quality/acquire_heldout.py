"""Apply the frozen eligibility rules and acquire the resulting held-out crops."""

import csv
import json
import sys
import time
import urllib.error
from pathlib import Path

from audit_vh_zeros import tile_totals
from maritime_inventory import HELD_OUT_PASSES, load_map, pass_key
from opensar import read_labels
from rebuild_opensar import (
    MAX_RESPONSE, ProcessClient, accepted_sources, check_run_budget, footprint_grid, read_crop, read_footprints,
)
from rebuild_replacements import footprint_coverage
from rebuild_shortlist import read_cached_crop
from screen_heldout import qualifying_passes, screen, screen_pass
from train_development_head import sha256, validate_development_split


def evaluation_passes(protocol_path, addendum_path, development_path):
    protocol = json.loads(protocol_path.read_bytes())
    addendum = json.loads(addendum_path.read_bytes())
    development = json.loads(development_path.read_bytes())
    validate_development_split(development)
    original_passes = {tuple(key) for key in protocol["held_out_passes"]}
    reserved = tuple(addendum["additional_reserved_pass"])
    used = {tuple(item["pass_key"]) for role in ("train", "validation") for item in development[role]}
    if (sha256(protocol_path) != addendum["base_protocol_sha256"]
            or sha256(development_path) != protocol["development_split_sha256"]
            or original_passes != HELD_OUT_PASSES or original_passes & used
            or reserved in original_passes | used or pass_key(addendum["source_slc"]) != reserved):
        raise ValueError("Evaluation sources overlap development or differ from the frozen protocol")
    return protocol, addendum


def screen_additional(run, addendum):
    archive = run / "train_labels.tar.zst"
    if sha256(archive) != addendum["additional_label_archive"]["sha256"]:
        raise ValueError("Reserved label archive differs from the frozen input")
    scene = addendum["source_slc"]
    samples = {sample.patch: sample for sample in read_labels(archive) if sample.scene == scene}
    entries, masks = read_footprints(archive, set(samples))
    if not samples or samples != {patch: sample for patch, (sample, _) in entries.items()}:
        raise ValueError("Reserved label archive failed annotation identity verification")
    land = load_map(run / "ne_10m_land_v5.1.1.geojson")
    ocean = load_map(run / "ne_10m_ocean_v5.1.1.geojson")
    with (run / "opensar_scene_mapping.csv").open(newline="") as file:
        mapping = {row["slc"]: row["grd"] for row in csv.DictReader(file, delimiter=";")}
    row = screen_pass(scene, list(entries.values()), masks, land, ocean, mapping)
    if row["mapped_grd"] != addendum["mapped_grd"]:
        raise ValueError("Additional acquisition differs from the frozen map")
    return row


def catalogue_product(product, metadata):
    original, = (row for row in metadata["products"] if row["Name"] == product + ".SAFE")
    if not original["GeoFootprint"] or not original["ContentDate"]:
        raise ValueError("Catalogue product has no verified geometry or acquisition time")
    aliases = [row["Name"].removesuffix(".SAFE") for row in metadata["products"]
               if row["Name"].endswith("_COG.SAFE") and row["Online"]
               and row["ContentDate"] == original["ContentDate"] and row["GeoFootprint"] == original["GeoFootprint"]]
    if len(aliases) > 1 or (not aliases and not original["Online"]):
        raise ValueError("Catalogue does not identify a unique usable edition")
    alias = aliases[0] if aliases else None
    accepted_sources(product, alias)
    return alias, original["GeoFootprint"]


def acquire(run, protocol_path, addendum_path, development_path, catalogue_path):
    started = time.monotonic()
    protocol, addendum = evaluation_passes(protocol_path, addendum_path, development_path)
    original_rows = screen(run, protocol_path)["pass_results"]
    additional_row = screen_additional(run, addendum)
    support = qualifying_passes([*original_rows, additional_row], protocol["min_crops_per_class_per_pass"])
    catalogue_evidence = json.loads(catalogue_path.read_bytes())
    catalogues = catalogue_evidence.get("catalogues", catalogue_evidence)
    sources = {}
    candidates = []
    for row in support:
        key = tuple(row["pass_key"])
        original = row["mapped_grd"]
        metadata = catalogues[key[1]]
        alias, geom = catalogue_product(original, metadata)
        archive_name = "train_labels.tar.zst" if row is additional_row else "test_labels.tar.zst"
        ids = {patch for patches in row["eligible"].values() for patch in patches}
        annotations, _ = read_footprints(run / archive_name, ids)
        selected = {"0": [], "1": []}
        covered_counts = {"0": 0, "1": 0}
        for label, patches in row["eligible"].items():
            for patch in patches:
                sample, coords = annotations[patch]
                if sample.scene != row["source_slc"] or str(sample.label) != label:
                    raise ValueError("Selected annotation differs from the screened sample")
                grid = footprint_grid(coords)
                covered, total = footprint_coverage(grid, geom)
                if total and covered == total:
                    covered_counts[label] += 1
                    if len(selected[label]) < protocol["max_candidates_per_class_per_pass"]:
                        selected[label].append((sample, archive_name, original, alias, grid))
        sources[key[1]] = {"catalogue": metadata, "full_catalogue_coverage_by_class": covered_counts}
        if all(len(items) >= protocol["min_crops_per_class_per_pass"] for items in selected.values()):
            candidates.extend(item for items in selected.values() for item in items)
    if len({pass_key(item[0].scene) for item in candidates}) < protocol["min_independent_passes"]:
        candidates.clear()
    if len(candidates) > protocol["max_total_process_requests"] or MAX_RESPONSE != protocol["max_process_response_bytes"]:
        raise ValueError("Acquisition exceeds the frozen request envelope")
    reserve = (len(candidates) + 2) * MAX_RESPONSE
    start_bytes = check_run_budget(run, reserve, started)
    target = run / "maritime-heldout"
    target.mkdir(exist_ok=True)
    results = []
    client = None
    requests = 0
    for sample, archive_name, original, alias, grid in candidates:
        check_run_budget(run, 2 * MAX_RESPONSE, started)
        patch = sample.patch
        record = {"patch": patch, "label": sample.label, "pass_key": pass_key(sample.scene),
                  "archive": archive_name, "original": original, "verified_alias": alias}
        try:
            payload = read_cached_crop(target, patch, original, alias, grid)
            if payload is None:
                if client is None:
                    client = ProcessClient()
                requests += 1
                body, info = client.fetch(original, grid, verified_alias=alias)
                (target / f"{patch}.tif").write_bytes(body)
                (target / f"{patch}.json").write_text(json.dumps(info, indent=2) + "\n")
            else:
                body, info = payload
            record.update(info)
            _, paired, covered, counts = read_crop(body, grid)
            tiles = tile_totals(paired, covered, covered, 2)["kept_tiles"]
            record.update(counts, kept_tiles=tiles)
            if counts["provider_valid_pixels"] != counts["footprint_pixels"] or not tiles:
                raise ValueError("Expected full provider coverage and usable paired tiles")
        except urllib.error.HTTPError as error:
            record["excluded"] = f"Copernicus response HTTP {error.code}"
        except (ValueError, KeyError, TimeoutError) as error:
            record["excluded"] = str(error)
        results.append(record)
        print(f'{patch}: {record.get("excluded", "eligible after provider checks")}', file=sys.stderr, flush=True)
    return {"protocol_sha256": sha256(protocol_path), "addendum_sha256": sha256(addendum_path),
            "sources": sources, "metadata_water_only_counts": {row["pass_key"][1]: row["water_only_counts"]
                                                                 for row in (*original_rows, additional_row)},
            "crops": results, "process_requests": requests, "allocated_before_bytes": start_bytes,
            "projected_storage_ceiling_bytes": start_bytes + reserve,
            "allocated_after_bytes": check_run_budget(run, 0, started), "elapsed_seconds": time.monotonic() - started}


if __name__ == "__main__":
    print(json.dumps(acquire(*map(Path, sys.argv[1:])), indent=2))
