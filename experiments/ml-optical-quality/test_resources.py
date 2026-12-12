from pathlib import Path
from tempfile import TemporaryDirectory
import unittest

from resources import BudgetError, FREE_RESERVE, Ledger, Resources, Usage, check_resources


class ResourceTests(unittest.TestCase):
    def setUp(self):
        directory = TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.directory = Path(directory.name)
        self.db = self.directory / "run-ledger.sqlite"
        self.headroom = Resources(free_bytes=FREE_RESERVE + 1_000_000)

    def test_inflight_guards_refuse_before_write_and_preserve_unrelated_files(self):
        unrelated = self.directory / "keep.txt"
        unrelated.write_text("keep")
        for observed, pending in [
            (Resources(FREE_RESERVE), 1),
            (Resources(FREE_RESERVE + 1, disk_bytes=5_000_000_000), 1),
            (Resources(FREE_RESERVE + 1, resident_bytes=4 * 1024**3), 0),
            (Resources(FREE_RESERVE + 1, elapsed_seconds=1800), 0),
        ]:
            with self.subTest(observed=observed), self.assertRaises(BudgetError):
                check_resources(observed, pending_disk=pending)
        self.assertEqual(unrelated.read_text(), "keep")

    def test_budget_persists_attempts_and_partial_transfers_across_runs(self):
        Ledger(self.db).reserve("first", "development", Usage(seconds=60, inbound=30, requests=12, process=12), self.headroom)
        Ledger(self.db).settle("first", Usage(seconds=5, inbound=20, requests=12, process=12))
        with self.assertRaisesRegex(BudgetError, "Process"):
            Ledger(self.db).reserve("second", "development", Usage(requests=1, process=1), self.headroom)
        self.assertEqual(Ledger(self.db).usage("development").inbound, 20)

    def test_unsettled_reservations_cannot_be_reused_and_distinct_patches_count_once(self):
        ledger = Ledger(self.db)
        ledger.reserve("archive", "development", Usage(inbound=2_900_000_000, patches=("p1",)), self.headroom)
        with self.assertRaises(BudgetError):
            ledger.reserve("another", "development", Usage(inbound=100_000_001), self.headroom)
        with self.assertRaises(BudgetError):
            ledger.settle("archive", Usage(patches=("unknown",)))
        ledger.settle("archive", Usage(inbound=5, patches=("p1",)))
        ledger.reserve("retry", "development", Usage(requests=1, patches=("p1",)), self.headroom)
        self.assertEqual(ledger.usage("development").patches, ("p1",))

    def test_request_constraints_and_cumulative_time_and_attempts(self):
        ledger = Ledger(self.db)
        with self.assertRaises(BudgetError):
            ledger.reserve("bad", "offline", Usage(requests=1), self.headroom)
        with self.assertRaises(BudgetError):
            ledger.reserve("big", "compatibility", Usage(requests=4, process=1), self.headroom)
        with self.assertRaises(BudgetError):
            ledger.reserve("big", "test", Usage(inbound=4_000_000_000), self.headroom)
        for index in range(16):
            ledger.reserve(str(index), "offline", Usage(seconds=1800), self.headroom)
        with self.assertRaises(BudgetError):
            ledger.reserve("overtime", "offline", Usage(seconds=1), self.headroom)
        ledger.reserve("requests", "test", Usage(requests=250), self.headroom)
        with self.assertRaises(BudgetError):
            ledger.reserve("extra", "development", Usage(requests=1), self.headroom)
