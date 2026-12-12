from dataclasses import replace
import unittest

from contracts import Grid
from preprocess import Band, InputContract, Raster, nearest, prepare


GRID = Grid("EPSG:32631", 500000, 6100000, 10, 3, 1)
CONTRACT = InputContract("fixture-v1", (Band("B02", .001, 0, .1, .05),
                                        Band("B09", .001, -.1, .2, .1)), 2, "DN")
RASTER = Raster(GRID, ("B02", "B09"), "DN", ((150, 400), (float("nan"), 0), (200, 300)),
                (True, False, True))


class PreprocessTests(unittest.TestCase):
    def test_scale_normalize_and_keep_padding_distinct(self):
        sample = prepare(RASTER, CONTRACT)
        self.assertEqual((sample.width, sample.height), (4, 2))
        self.assertEqual(sample.valid, (True, False, True, False, False, False, False, False))
        self.assertEqual(sample.padding, (False, False, False, True, True, True, True, True))
        for index, expected in ((0, (1., 1.)), (2, (2., 0.))):
            for value, reference in zip(sample.pixels[index], expected, strict=True):
                self.assertAlmostEqual(value, reference, places=12)
        self.assertEqual(sample.pixels[1], (0., 0.))

    def test_bad_contract_never_invokes_a_downstream_encoder(self):
        failures = [
            replace(RASTER, bands=("B09", "B02")),
            replace(RASTER, bands=("B02",)),
            replace(RASTER, units="dB"),
            replace(RASTER, valid=(True,)),
            replace(RASTER, valid=(False,) * 3),
            replace(RASTER, valid=(True,) * 3),
            replace(RASTER, pixels=((1,), (2,), (3,))),
        ]
        for raster in failures:
            invoked = []
            with self.subTest(raster=raster), self.assertRaises(ValueError):
                invoked.append(prepare(raster, CONTRACT))
            self.assertEqual(invoked, [])

    def test_categorical_mapping_uses_pixel_centres_and_no_interpolation(self):
        coarse = replace(GRID, width=2, metres=20)
        target = replace(GRID, west=GRID.west - 10, width=6)
        self.assertEqual(nearest(coarse, target, (3, 8)), (None, 3, 3, 8, 8, None))
        with self.assertRaises(ValueError):
            nearest(coarse, replace(target, crs="EPSG:32632"), (3, 8))
