import unittest

from experiment import (
    DISK_CAP, FREE_RESERVE, RAM_CAP, TIME_CAP, Sample, assessment, binary_metrics,
    check_resources, parse_binary_label, to_db, validate_contract, validate_splits,
)


class ExperimentTests(unittest.TestCase):
    def test_resource_refusal(self):
        check_resources(0, DISK_CAP, FREE_RESERVE + DISK_CAP)
        cases = [
            (1, DISK_CAP, FREE_RESERVE + DISK_CAP, 0, 0),
            (0, 1, FREE_RESERVE, 0, 0),
            (0, 0, FREE_RESERVE, RAM_CAP, 0),
            (0, 0, FREE_RESERVE, 0, TIME_CAP),
        ]
        for case in cases:
            with self.subTest(case=case), self.assertRaises(ValueError):
                check_resources(*case)

    def test_label_and_provenance(self):
        self.assertEqual(parse_binary_label(" YES "), 1)
        self.assertEqual(parse_binary_label("0"), 0)
        for uncertain in ("", "unknown", None):
            with self.subTest(uncertain=uncertain), self.assertRaises(ValueError):
                parse_binary_label(uncertain)
        with self.assertRaises(ValueError):
            Sample("", "patch", 0)

    def test_contract_and_reference_values(self):
        validate_contract(("VV", "VH"), "linear_power", (2, 3, 2), (2, 3))
        for bands, units, shape in [
            (("VH", "VV"), "linear_power", (2, 3, 2)),
            (("VV",), "linear_power", (2, 3, 1)),
            (("VV", "VH"), "unknown", (2, 3, 2)),
            (("VV", "VH"), "dB", (3, 2, 2)),
        ]:
            with self.subTest(bands=bands, units=units, shape=shape):
                with self.assertRaises(ValueError):
                    validate_contract(bands, units, shape, (2, 3))
        self.assertAlmostEqual(to_db(0.01, "linear_power"), -20.0)
        self.assertEqual(to_db(-13.5, "dB"), -13.5)
        for value in (0.0, -0.01, float("nan"), float("inf")):
            with self.subTest(value=value), self.assertRaises(ValueError):
                to_db(value, "linear_power")

    def test_split_leakage_and_class_support(self):
        splits = {
            name: [Sample(name, "positive", 1), Sample(name, "negative", 0)]
            for name in ("train", "validation", "test")
        }
        validate_splits(splits)
        with self.assertRaisesRegex(ValueError, "leakage"):
            validate_splits(splits, debug_scenes=["test"])
        with self.assertRaisesRegex(ValueError, "leakage"):
            validate_splits({**splits, "test": splits["train"]})
        with self.assertRaisesRegex(ValueError, "both classes"):
            validate_splits({**splits, "test": splits["test"][:1]})

    def test_metrics_and_unavailable_outcomes(self):
        metrics = binary_metrics([0, 0, 1, 1, 1], [0, 1, 0, 1, 1])
        self.assertEqual(
            (metrics["tn"], metrics["fp"], metrics["fn"], metrics["tp"]), (1, 1, 1, 2)
        )
        self.assertAlmostEqual(metrics["f1"], 2 / 3)
        self.assertIsNone(binary_metrics([0, 0], [0, 0])["precision"])
        self.assertIsNone(binary_metrics([0, 0], [0, 0])["recall"])
        with self.assertRaises(ValueError):
            binary_metrics([0], [])
        self.assertEqual(assessment(0.5, 0.5, "stub")["status"], "potential_rfi")
        self.assertEqual(assessment(0.49, 0.5, "stub")["status"], "no_rfi_flagged")
        for score in (None, float("nan"), float("inf"), -0.01):
            with self.subTest(score=score):
                self.assertEqual(
                    assessment(score, 0.5, "stub")["status"], "assessment_unavailable"
                )
