from dataclasses import replace
from fractions import Fraction
import unittest

from assessment import Flag as F
from contracts import Grid, SourceLabel as L
from scoring import CohortPatch, Output, score
from test_contracts import SOURCE


def cohort(*, cloud_hits=30, shadow_hits=25, false_flags=0, baseline_water=0):
    grid = Grid("EPSG:32631", 500000, 6100000, 10, 150, 1)
    result = []
    for index in range(5):
        source = replace(SOURCE, product_id=f"held-out-{index}")
        def output(values):
            return Output(source, grid, tuple(values))
        cloud = cloud_hits if isinstance(cloud_hits, int) else cloud_hits[index]
        prediction = [F.CLOUD] * cloud + [F.CLEAR] * (50 - cloud)
        prediction += [F.SHADOW] * shadow_hits + [F.CLEAR] * (50 - shadow_hits)
        prediction += [F.CLOUD] * false_flags + [F.CLEAR] * (50 - false_flags)
        scl = [F.CLOUD] * 25 + [F.CLEAR] * 25 + [F.SHADOW] * 25 + [F.CLEAR] * 25
        scl += [F.SHADOW] * baseline_water + [F.CLEAR] * (50 - baseline_water)
        cld = [F.CLOUD] * 25 + [F.CLEAR] * 125
        result.append(CohortPatch(str(index), source, grid,
                    (L.CLOUD,) * 50 + (L.SHADOW,) * 50 + (L.CLEAR_WATER,) * 50,
                    (True,) * 150, {"ml": output(prediction), "scl": output(scl), "cld": output(cld)}))
    return result


class ScoreTests(unittest.TestCase):
    def test_exact_gain_tie_and_pooled_metric_counts(self):
        result = score(cohort())
        self.assertEqual(result.outcome, "improvement")
        self.assertEqual(result.comparators, {F.CLOUD: "scl", F.SHADOW: "scl"})
        self.assertEqual(result.gains[F.CLOUD], Fraction(1, 10))
        self.assertEqual(result.paired[F.CLOUD], {str(i): Fraction(1, 10) for i in range(5)})
        metrics = result.methods["ml"].targets[F.CLOUD].pooled
        self.assertEqual((metrics.tp, metrics.fp, metrics.fn, metrics.tn), (150, 0, 100, 500))
        self.assertEqual(metrics.metrics(), {"recall": Fraction(3, 5), "precision": Fraction(1),
                                            "f1": Fraction(3, 4), "iou": Fraction(3, 5)})
        self.assertNotIn(F.SHADOW, result.methods["cld"].targets)

    def test_false_flags_majority_and_other_target_guard(self):
        for condition in (dict(false_flags=3, baseline_water=2), dict(false_flags=2),
                          dict(cloud_hits=(50, 50, 25, 25, 25)), dict(shadow_hits=22)):
            with self.subTest(condition=condition):
                self.assertEqual(score(cohort(**condition)).outcome, "no_meaningful_gain")
        self.assertEqual(score(cohort(false_flags=1)).outcome, "improvement")

    def test_unavailable_positive_is_missed_and_comparison_cannot_pass(self):
        patches = cohort()
        patch = patches[0]
        output = patch.outputs["ml"]
        patches[0] = replace(patch, outputs={
            **patch.outputs, "ml": replace(output, flags=(None,) + output.flags[1:])})
        report = score(patches)
        self.assertEqual(report.outcome, "insufficient_evidence")
        group = report.methods["ml"].targets[F.CLOUD].groups["0"]
        self.assertEqual((group.tp, group.unavailable_positive), (29, 1))
        self.assertEqual(group.metrics()["recall"], Fraction(29, 50))
        self.assertEqual(report.methods["ml"].availability, (749, 750))
        self.assertEqual(report.support["0"][L.CLOUD], (50, 50))

    def test_common_retention_insufficient_group_counts_and_unmatched_output(self):
        patches = cohort()
        patch = patches[0]
        patches[0] = replace(patch, eligible=(False,) + patch.eligible[1:])
        report = score(patches)
        self.assertEqual(report.outcome, "insufficient_evidence")
        self.assertEqual(report.support["0"][L.CLOUD], (49, 50))
        self.assertIsNone(score([]).methods["scl"].targets[F.CLOUD].pooled.metrics()["recall"])
        patches[0] = replace(patch, outputs={**patch.outputs, "scl": replace(
            patch.outputs["scl"], grid=replace(patch.grid, west=patch.grid.west + 10))})
        self.assertEqual(score(patches).methods["scl"].availability, (600, 750))

    def test_higher_cld_recall_is_the_cloud_comparator(self):
        patches = cohort()
        for index, patch in enumerate(patches):
            output = patch.outputs["cld"]
            patches[index] = replace(patch, outputs={**patch.outputs, "cld": replace(
                output, flags=(F.CLOUD,) * 29 + (F.CLEAR,) * 121)})
        report = score(patches)
        self.assertEqual(report.comparators[F.CLOUD], "cld")
        self.assertEqual(report.outcome, "no_meaningful_gain")

    def test_one_acquisition_cannot_be_split_into_multiple_scoring_groups(self):
        patch = cohort()[0]
        other_grid = replace(patch.grid, west=patch.grid.west + 2_000)
        with self.assertRaisesRegex(ValueError, "multiple scoring groups"):
            score([patch, replace(patch, group="other", grid=other_grid, outputs={})])
