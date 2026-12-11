import unittest

import numpy as np
from rasterio.features import bounds

from offshore_screen import footprint_avoids_mapped_land, source_contrast


class OffshoreScreenTests(unittest.TestCase):
    def test_partial_land_overlap_excludes_the_footprint(self):
        land = {"type": "Polygon", "coordinates": [[
            [6.8, 55.8], [7, 55.8], [7, 56], [6.8, 56], [6.8, 55.8],
        ]]}
        known_land = [(bounds(land), land)]
        water = ((6.1, 6.1, 6.6, 6.6), (55.7, 55.9, 55.9, 55.7), (), ())
        crosses_shore = ((6.7, 6.7, 6.9, 6.9), (55.7, 55.9, 55.9, 55.7), (), ())
        self.assertTrue(footprint_avoids_mapped_land(water, known_land))
        self.assertFalse(footprint_avoids_mapped_land(crosses_shore, known_land))

    def test_raw_contrast_uses_annotated_pixels_and_nearby_control(self):
        annotation = np.zeros((64, 64), dtype=bool)
        annotation[20:40, 20:40] = True
        power = np.ones(annotation.shape, dtype=np.float32)
        power[annotation] = 4
        result = source_contrast(power, annotation)
        self.assertEqual(result["inside_pixels"], 400)
        self.assertAlmostEqual(result["median_contrast_db"], 10 * np.log10(4))
