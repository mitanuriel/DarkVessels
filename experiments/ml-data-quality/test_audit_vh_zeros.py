import unittest

import numpy as np

from audit_vh_zeros import floor_db, tile_totals


class CensoredPowerAuditTests(unittest.TestCase):
    def test_reference_floor_leaves_coverage_separate_and_retains_measured_power(self):
        bands = np.array([[[0.01, 0.0], [0.1, 0.01], [float("nan"), -1.0]]], dtype=np.float32)
        coverage = np.array([[True, True, False]])
        db = floor_db(bands, coverage)
        np.testing.assert_allclose(db[0, :2], [[-20.0, -100.0], [-10.0, -20.0]], atol=1e-5)
        np.testing.assert_array_equal(db[0, 2], [0.0, 0.0])
        self.assertEqual(bands[0, 0, 1], 0.0)
        with self.assertRaises(ValueError):
            floor_db(bands, np.ones_like(coverage))

    def test_tile_census_distinguishes_covered_from_paired_power(self):
        covered = np.ones((4, 4), dtype=bool)
        paired = covered.copy()
        paired[0, 0] = False
        marked = np.zeros_like(covered)
        marked[1, 1] = True
        self.assertEqual(tile_totals(paired, covered, marked, 4), {
            "kept_tiles": 0, "covered_tiles": 1, "kept_marked_tiles": 0, "covered_marked_tiles": 1,
        })
        self.assertEqual(tile_totals(paired, covered, marked, 2), {
            "kept_tiles": 3, "covered_tiles": 4, "kept_marked_tiles": 0, "covered_marked_tiles": 1,
        })
