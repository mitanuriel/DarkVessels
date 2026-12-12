import unittest

import numpy as np

from maritime_inventory import HELD_OUT_PASSES
from train_development_head import fit_linear, validate_development_split, validation_result


class DevelopmentHeadTests(unittest.TestCase):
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
