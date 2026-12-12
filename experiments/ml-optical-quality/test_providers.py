from dataclasses import replace
from fractions import Fraction
import unittest

from assessment import Flag
from contracts import SourceLabel as L
from providers import Validation, cld_flag, scl_flag, select_cld
from test_contracts import GRID, SOURCE


AB = (L.THICK, L.THIN, L.CLEAR, L.SHADOW)
A = Validation("a", "validation", SOURCE, SOURCE, GRID, GRID, AB, (80, 60, 10, 20))


class ComparatorTests(unittest.TestCase):
    def test_scl_primary_mapping_and_cld_boundaries(self):
        actual = tuple(scl_flag(value) for value in (0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, None))
        self.assertEqual(actual, (None, None, Flag.CLEAR, Flag.SHADOW, Flag.CLEAR,
                                 Flag.CLEAR, Flag.CLEAR, Flag.CLEAR, Flag.CLOUD,
                                 Flag.CLOUD, Flag.CLOUD, Flag.CLEAR, None, None))
        self.assertIs(cld_flag(100, 100), Flag.CLOUD)
        self.assertIs(cld_flag(99.9, 100), Flag.CLEAR)
        self.assertIs(cld_flag(0, 0), Flag.CLOUD)
        for value in (-1, 101, float("nan"), None, True):
            self.assertIsNone(cld_flag(value, 50))

    def test_exact_candidates_and_highest_threshold_tie_break(self):
        selection = select_cld((A,))
        self.assertEqual(len(selection.candidates), 101)
        self.assertEqual(selection.winner.threshold, 60)
        self.assertEqual(selection.winner.objective, 1)
        self.assertEqual(selection.candidates[80].recall, Fraction(1, 2))
        self.assertEqual(selection.candidates[20].false_flag, Fraction(1, 2))
        self.assertEqual(selection.winner.groups[0].cloud_tp, 2)

    def test_lower_false_flag_rate_breaks_objective_tie(self):
        row = replace(A, cld=(20, 20, 20, 20))
        self.assertEqual(select_cld((row,)).winner.threshold, 100)

    def test_macro_weights_groups_equally_and_omits_excluded_pixels(self):
        row = replace(A, group="b", labels=(L.THICK, L.CLEAR, None, None),
                      cld=(40, 20, None, None),
                      reference_source=replace(SOURCE, product_id="other"),
                      provider_source=replace(SOURCE, product_id="other"))
        scored = select_cld((A, row)).candidates[60]
        self.assertEqual(scored.recall, Fraction(1, 2))
        self.assertEqual(scored.false_flag, 0)

    def test_only_matched_validation_population_is_accepted(self):
        for row in (replace(A, split="test"), replace(A, split="train"),
                    replace(A, cld=(80, None, 10, 20)), replace(A, labels=(L.THICK,) * 4),
                    replace(A, provider_source=replace(SOURCE, product_id="other")),
                    replace(A, provider_grid=replace(GRID, west=GRID.west + 10))):
            with self.subTest(row=row), self.assertRaises(ValueError):
                select_cld((row,))
        with self.assertRaises(ValueError):
            select_cld((A, A))
