from dataclasses import replace
import unittest

from assessment import Flag, Method, assess
from test_contracts import GRID, SOURCE


ML = Method("ml", "prep-v1", "head-v1", "fixture-argmax", (Flag.CLOUD, Flag.SHADOW))


class AssessmentTests(unittest.TestCase):
    def test_partial_coverage_produces_qualified_masks(self):
        result = assess(SOURCE, GRID, (True, True, True, False), ML,
                        (Flag.CLOUD, None, Flag.CLEAR, Flag.SHADOW))
        self.assertEqual(result.status, "potential_obscuration")
        self.assertEqual(result.assessed, (True, False, True, False))
        self.assertEqual(result.cloud, (True, None, False, None))
        self.assertEqual(result.shadow, (False, None, False, None))
        self.assertEqual(result.reasons, (None, "output_unavailable", None, "invalid_data"))
        self.assertEqual(result.coverage, (2, 3))
        self.assertEqual((result.acquisition, result.grid, result.method), (SOURCE, GRID, ML))

    def test_missing_and_malformed_outputs_return_unavailable(self):
        for predictions in (None, (Flag.CLEAR,), ("clear",) * 4):
            result = assess(SOURCE, GRID, (True,) * 4, ML, predictions)
            self.assertEqual(result.status, "assessment_unavailable")
            self.assertEqual(result.cloud, (None,) * 4)

    def test_clean_assessed_pixels_and_cloud_only_output(self):
        cld = replace(ML, name="cld", targets=(Flag.CLOUD,))
        result = assess(SOURCE, GRID, (True,) * 4, cld, (Flag.CLEAR, None, Flag.CLEAR, None))
        self.assertEqual(result.status, "no_obscuration_flagged")
        self.assertIsNone(result.shadow)
        self.assertEqual(result.coverage, (2, 4))
