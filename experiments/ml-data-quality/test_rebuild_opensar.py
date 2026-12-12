import unittest

import numpy as np
from rasterio.io import MemoryFile
from rasterio.transform import from_origin
from rasterio.warp import transform_geom

from rebuild_opensar import PILOT_COG, PILOT_GRD, accepted_sources, read_crop, token_counts
from rebuild_replacements import footprint_coverage
from rebuild_shortlist import verified_reprocessed_alias


class RebuildTests(unittest.TestCase):
    def test_catalogue_screen_distinguishes_full_and_partial_footprints(self):
        left, bottom, right, top = 326630, 6190390, 326790, 6190470

        def rectangle(east):
            return {"type": "Polygon", "coordinates": [[
                [left, bottom], [east, bottom], [east, top], [left, top], [left, bottom],
            ]]}

        grid = (32632, [left, bottom, right, top], 16, 8, rectangle(right))
        complete = transform_geom("EPSG:32632", "EPSG:4326", rectangle(right))
        partial = transform_geom("EPSG:32632", "EPSG:4326", rectangle((left + right) / 2))
        self.assertEqual(footprint_coverage(grid, complete), (128, 128))
        self.assertEqual(footprint_coverage(grid, partial), (64, 128))

    def test_reprocessed_source_requires_same_time_and_subpixel_footprint_shift(self):
        corners = [[5, 55], [6, 55], [6, 56], [5, 56], [5, 55]]

        def metadata(name, shift, time):
            ring = [[lon + shift, lat] for lon, lat in corners]
            return {"Name": name + ".SAFE", "Online": True, "ContentDate": time,
                    "GeoFootprint": {"type": "MultiPolygon", "coordinates": [[ring]]}}

        stamp = {"Start": "2020-03-20T17:17:51.000Z", "End": "2020-03-20T17:18:22.000Z"}
        editions = {"comparison_epsg": 32632, "mapped_original": metadata(PILOT_GRD, 0, stamp),
                    "process_cog": metadata(PILOT_COG, 0.00002, stamp)}
        alias, shift = verified_reprocessed_alias(editions, PILOT_GRD)
        self.assertEqual(alias, PILOT_COG)
        self.assertGreater(shift, 0)
        for geometry_shift, timestamp in ((0.002, stamp), (0.00002, {**stamp, "End": "different"})):
            editions["process_cog"] = metadata(PILOT_COG, geometry_shift, timestamp)
            with self.assertRaises(ValueError):
                verified_reprocessed_alias(editions, PILOT_GRD)

    def test_only_the_verified_cog_alias_is_accepted(self):
        self.assertEqual({name for name, _ in accepted_sources(PILOT_GRD, PILOT_COG)}, {
            PILOT_GRD, PILOT_COG,
        })
        different_datatake = PILOT_COG.replace("03A9DA", "03A9DB")
        with self.assertRaises(ValueError):
            accepted_sources(PILOT_GRD, different_datatake)
        with self.assertRaises(ValueError):
            accepted_sources(PILOT_GRD, PILOT_COG.removesuffix("_COG"))

    def test_provider_coverage_does_not_make_zero_vh_a_valid_db_value(self):
        left, bottom, right, top = 326630, 6190390, 326790, 6190470
        polygon = {"type": "Polygon", "coordinates": [[
            [left, bottom], [right, bottom], [right, top], [left, top], [left, bottom],
        ]]}
        grid = (32632, [left, bottom, right, top], 16, 8, polygon)
        with MemoryFile() as memory:
            with memory.open(
                driver="GTiff", width=16, height=8, count=3, dtype="float32",
                crs="EPSG:32632", transform=from_origin(left, top, 10, 10),
            ) as output:
                data = np.ones((3, 8, 16), dtype="float32")
                data[1, 0, 0] = 0.0
                output.write(data)
            _, valid, covered, counts = read_crop(memory.read(), grid)
        self.assertEqual(counts["provider_valid_pixels"], 128)
        self.assertEqual(counts["vh_nonpositive"], 1)
        self.assertFalse(valid[0, 0])
        target = np.zeros_like(valid)
        target[1, 1] = True
        tokens = token_counts(valid, covered, target)
        self.assertEqual(tokens["complete_encoder_tokens"], 1)
        self.assertEqual(tokens["complete_covered_tokens_touching_rfi"], 1)
        self.assertEqual(tokens["complete_encoder_tokens_touching_rfi"], 0)
