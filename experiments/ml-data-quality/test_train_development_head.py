import unittest

import numpy as np

from maritime_inventory import HELD_OUT_PASSES
from score_heldout import score_group, supported_crops
from screen_heldout import qualifying_passes
from train_development_head import fit_linear, validate_development_split, validation_result


class DevelopmentHeadTests(unittest.TestCase):
    def test_scoring_reports_errors_for_each_method_on_the_same_patches(self):
        rows = [
            {"pass_key": ("S1A", "000001"), "patch": "p", "label": 1, "kept_pixel_fraction": 0.6,
             "predictions": {"head": 0, "baseline": 1}},
            {"pass_key": ("S1A", "000001"), "patch": "n", "label": 0, "kept_pixel_fraction": 0.2,
             "predictions": {"head": 1, "baseline": 0}},
        ]
        self.assertEqual(len(supported_crops(rows, minimum=1)), 1)
        self.assertFalse(supported_crops([rows[0], {**rows[1], "excluded": "coverage"}], minimum=1))
        result = score_group(rows)["methods"]
        self.assertEqual(result["head"]["missed_positive_patches"], ["p"])
        self.assertEqual(result["head"]["false_positive_patches"], ["n"])
        self.assertEqual(result["head"]["metrics"]["false_positive_rate"], 1)
        self.assertEqual(result["baseline"]["metrics"]["f1"], 1)

    def test_heldout_support_counts_passes_with_both_classes(self):
        rows = [
            {"pass_key": ("S1A", "000001"), "eligible": {"0": list(range(20)), "1": list(range(20))}},
            {"pass_key": ("S1A", "000002"), "eligible": {"0": [1, 2], "1": [3]}},
        ]
        self.assertEqual(qualifying_passes(rows, min_per_class=2), rows[:1])
        rows[1]["eligible"]["1"].append(4)
        self.assertEqual(qualifying_passes(rows, min_per_class=2), rows)

    def test_development_split_refuses_a_pass_from_the_sealed_test_set(self):
        def pair(orbit):
            return [{"pass_key": ["S1A", orbit], "label": label, "patch": f"{orbit}-{label}"}
                    for label in (0, 1)]

        protocol = {"sealed_test_passes": sorted(HELD_OUT_PASSES),
                    "train": pair("035612") + pair("038521"), "validation": pair("038490")}
        self.assertEqual(len(validate_development_split(protocol)), 6)
        for invalid in ("035612", "031860"):
            with self.assertRaises(ValueError):
                validate_development_split({**protocol, "validation": pair(invalid)})

    def test_linear_head_fits_and_validates_with_a_constant_feature(self):
        x = np.array([[-2, 1], [-1, 1], [1, 1], [2, 1]], dtype=float)
        head = fit_linear(x, np.array([0, 0, 1, 1]), penalty=1.0)
        result = validation_result(head, np.array([[-1.5, 1], [1.5, 1]]), [0, 1], (0.25, 0.5, 0.75))
        self.assertEqual(result["selection"]["predictions"], [0, 1])
        self.assertEqual(result["selection"]["threshold"], 0.5)
