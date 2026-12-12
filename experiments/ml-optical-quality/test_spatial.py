from dataclasses import replace
import unittest

from preprocess import prepare
from spatial import Features, segment
from test_preprocess import CONTRACT, RASTER


class Stub:
    training = False
    parameters_trainable = False

    def encode(self, sample):
        return Features(2, 1, ((1., 2.), (3., 4.)))


class SpatialTests(unittest.TestCase):
    def test_token_locations_are_preserved_and_padding_removed(self):
        sample = prepare(RASTER, CONTRACT)
        outputs = segment(sample, Stub(), lambda token: (token[0], 0., 0., token[1]), patch_size=2)
        self.assertEqual(outputs, ((1., 0., 0., 2.), None, (3., 0., 0., 4.)))

    def test_training_or_unfrozen_encoder_is_refused(self):
        sample = prepare(RASTER, CONTRACT)
        for attribute in ("training", "parameters_trainable"):
            stub = Stub()
            setattr(stub, attribute, True)
            with self.assertRaisesRegex(ValueError, "frozen"):
                segment(sample, stub, lambda token: self.fail("head reached"), patch_size=2)

    def test_wrong_shapes_and_nonfinite_values_are_refused(self):
        sample = prepare(RASTER, CONTRACT)
        for feature in (
            Features(1, 2, ((1., 2.), (3., 4.))),
            Features(2, 1, ((1., 2.), (3.,))),
            Features(2, 1, ((1., 2.), (3., float("nan")))),
        ):
            stub = Stub()
            stub.encode = lambda sample: feature
            with self.assertRaises(ValueError):
                segment(sample, stub, lambda token: self.fail("head reached"), patch_size=2)
        for logits in ((0.,), (0., 0., 0., float("inf"))):
            with self.assertRaises(ValueError):
                segment(sample, Stub(), lambda token: logits, patch_size=2)
