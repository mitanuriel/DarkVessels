import unittest

import numpy as np
from rasterio.io import MemoryFile
from rasterio.transform import from_origin

from rebuild_opensar import PILOT_COG, PILOT_GRD, accepted_sources, read_crop, token_counts


class RebuildTests(unittest.TestCase):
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
