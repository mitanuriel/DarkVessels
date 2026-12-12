import unittest

from rasterio.features import bounds

from maritime_inventory import HELD_OUT_PASSES, footprint_is_marine, match_grd, pass_key, rasterize_scene


class MaritimeInventoryTests(unittest.TestCase):
    def test_grouping_is_independent_of_product_type_suffix_and_slice(self):
        source = "S1A_IW_SLC__1SDV_20200327T102857_20200327T102924_031860_03AD56_7889.SAFE"
        alias = "S1A_IW_GRDH_1SDV_20200327T102858_20200327T102923_031860_03AD56_97E0_COG.SAFE"
        self.assertEqual(pass_key(source), pass_key(alias))
        self.assertIn(pass_key(alias), HELD_OUT_PASSES)
        with self.assertRaises(ValueError):
            pass_key("unknown-scene")

    def test_mapping_requires_a_unique_acquisition_prefix(self):
        slc = "S1A_IW_SLC__1SDV_20200420T120600_20200420T120628_032211_03B9B5_8C10.SAFE"
        base = slc.removesuffix(".SAFE")
        self.assertEqual(match_grd(slc, {base: "original"}), ("original", "exact"))
        self.assertEqual(match_grd(slc, {base + "E": "candidate"})[0], "candidate")
        self.assertIsNone(match_grd(slc, {base + "E": "a", base + "F": "b"})[0])

    def test_requires_mapped_ocean_and_rejects_land_intersection(self):
        def polygon(west, east):
            return {"type": "Polygon", "coordinates": [[
                [west, 55.0], [east, 55.0], [east, 55.2], [west, 55.2], [west, 55.0],
            ]]}

        ocean = polygon(6.0, 6.1)
        land = polygon(6.1, 6.2)
        water = ((6.01, 6.01, 6.07, 6.07), (55.02, 55.18, 55.18, 55.02), (), ())
        crosses = ((6.07, 6.07, 6.13, 6.13), (55.02, 55.18, 55.18, 55.02), (), ())
        no_ocean_coverage = ((5.9, 5.9, 5.95, 5.95), (55.02, 55.18, 55.18, 55.02), (), ())
        grid, mask = rasterize_scene(
            [(None, coords) for coords in (water, crosses, no_ocean_coverage)],
            [(bounds(land), land)], [(bounds(ocean), ocean)],
        )
        self.assertTrue(footprint_is_marine(water, grid, mask))
        self.assertFalse(footprint_is_marine(crosses, grid, mask))
        self.assertFalse(footprint_is_marine(no_ocean_coverage, grid, mask))
