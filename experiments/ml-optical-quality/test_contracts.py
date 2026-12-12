from dataclasses import replace
import unittest

from contracts import Acquisition, Grid, SourceLabel, eligible_labels, reference

GRID = Grid("EPSG:32631", 500000, 6100000, 10, 4, 1)
SOURCE = Acquisition("original", "S2A", "2024-01-02T10:00:00Z", "05.10", "manifest-sha")


class ProvenanceTests(unittest.TestCase):
    def test_only_matched_original_and_grid_are_accepted(self):
        reference(SOURCE, SOURCE, GRID, GRID)
        for secondary in [replace(SOURCE, product_id="other"), replace(SOURCE, sensing_time="2024-01-02T10:00:01Z")]:
            with self.assertRaisesRegex(ValueError, "acquisition"):
                reference(SOURCE, secondary, GRID, GRID)
        with self.assertRaisesRegex(ValueError, "grid"):
            reference(SOURCE, SOURCE, GRID, replace(GRID, west=GRID.west + 10))

    def test_missing_provenance_and_invalid_geometry(self):
        for field in ("product_id", "spacecraft", "sensing_time", "processing_baseline", "record_id"):
            with self.subTest(field=field), self.assertRaises(ValueError):
                replace(SOURCE, **{field: ""})
        with self.assertRaises(ValueError):
            replace(GRID, metres=-10)

    def test_eligibility_masks_keep_invalid_ambiguous_and_unknown_distinct(self):
        result = eligible_labels("cloudsen12-high", (0, 1, 99, None), (True, False, True, True))
        self.assertEqual(result, (SourceLabel.CLEAR, None, None, None))
        with self.assertRaises(ValueError):
            eligible_labels("cloudsen12-high", (7,), (True,))
        with self.assertRaises(ValueError):
            eligible_labels("cloudsen12-scribble", (0,), (True,))

    def test_marida_water_requires_independent_confirmation(self):
        labels = ("water", "cloud", "cloud-shadow", "other", "water")
        result = eligible_labels("marida", labels, (True,) * 5, (False, False, False, False, True))
        self.assertEqual(result, (None, SourceLabel.CLOUD, SourceLabel.SHADOW, None, SourceLabel.CLEAR_WATER))
