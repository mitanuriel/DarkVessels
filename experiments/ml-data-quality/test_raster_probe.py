import unittest

import numpy as np

from raster_probe import calibrated_db, complete_token_mask


class RadarTests(unittest.TestCase):
    def test_masked_pixels_are_excluded_and_valid_values_convert_once(self):
        bands = np.array([[[0.01, 0.1], [float("nan"), 0.0]]], dtype=np.float32)
        mask = np.array([[True, False]])
        result = calibrated_db(bands, mask, "linear_power")
        np.testing.assert_allclose(result[0, 0], [-20.0, -10.0], atol=1e-5)
        np.testing.assert_array_equal(result[0, 1], [0.0, 0.0])
        np.testing.assert_array_equal(calibrated_db(result, mask, "dB"), result)
        with self.assertRaises(ValueError):
            calibrated_db(bands, np.ones_like(mask), "linear_power")
        with self.assertRaises(ValueError):
            calibrated_db(bands, np.zeros_like(mask), "linear_power")

    def test_incomplete_tokens_are_excluded(self):
        mask = np.ones((8, 16), dtype=bool)
        mask[0, 8] = False
        token_mask = complete_token_mask(mask, 8)
        self.assertTrue(token_mask[:, :8].all())
        self.assertFalse(token_mask[:, 8:].any())
        with self.assertRaises(ValueError):
            complete_token_mask(mask[:, 8:], 8)
