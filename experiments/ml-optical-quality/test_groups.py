from dataclasses import replace
from itertools import chain
import unittest

from contracts import Grid, SourceLabel as L
from groups import Patch, audit_groups


def patch(split, index, block, labels):
    key = f"{split}-{index}"
    grid = Grid("EPSG:32631", block * 20_000, 6100000, 10, len(labels), 1)
    return Patch(key, split, key, key, (key,), grid, tuple(labels))


class GroupTests(unittest.TestCase):
    def test_full_fixture_passes_all_approved_floors(self):
        train = tuple(chain.from_iterable((label,) * 256 for label in (L.CLEAR, L.THICK, L.THIN, L.SHADOW)))
        validation = tuple(chain.from_iterable((label,) * 128 for label in (L.CLEAR, L.THICK, L.THIN, L.SHADOW)))
        test = (L.CLOUD,) * 50 + (L.SHADOW,) * 50 + (L.CLEAR_WATER,) * 50
        groups = [patch("train", i, i, train) for i in range(12)]
        groups += [patch("validation", i, i + 12, validation) for i in range(8)]
        groups += [patch("test", i, i + 20, test) for i in range(5)]
        audit = audit_groups(groups)
        self.assertEqual(audit.shortfalls, ())
        self.assertEqual(len(audit.groups), 25)

    def test_large_pixel_count_does_not_replace_acquisition_support(self):
        audit = audit_groups([patch("test", 0, 10, (L.CLOUD,) * 1000)])
        self.assertIn("test:cloud groups 1 < 5", audit.shortfalls)

    def test_alias_overlap_and_related_roi_leakage(self):
        train = patch("train", 0, 0, (L.CLEAR,))
        test = patch("test", 0, 1, (L.CLOUD,))
        for item in (replace(test, pass_id=train.pass_id), replace(test, grid=train.grid),
                     replace(test, aliases=train.aliases), replace(test, roi_cluster=train.roi_cluster)):
            with self.subTest(item=item), self.assertRaisesRegex(ValueError, "leakage"):
                audit_groups([train, item])
        debug = replace(train, patch_id="debug", split="debug")
        with self.assertRaisesRegex(ValueError, "leakage"):
            audit_groups([train, debug])

    def test_overlap_within_pass_is_counted_once_and_conflicts_are_rejected(self):
        main = patch("test", 0, 1, (L.CLOUD,) * 49)
        duplicate = replace(main, patch_id="alias-patch")
        audit = audit_groups([main, duplicate])
        self.assertEqual(audit.groups[0].counts[L.CLOUD], 49)
        with self.assertRaisesRegex(ValueError, "Conflicting"):
            audit_groups([main, replace(duplicate, labels=(L.SHADOW,) * 49)])

    def test_one_alias_cannot_name_different_canonical_passes(self):
        main = patch("test", 0, 1, (L.CLOUD,) * 49)
        conflict = replace(main, patch_id="other-patch", pass_id="different-pass")
        with self.assertRaisesRegex(ValueError, "alias"):
            audit_groups([main, conflict])
