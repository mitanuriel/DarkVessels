from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

from resources import BudgetError, DISK_CAP, FREE_RESERVE, ExternalResources, Ledger, Resources, Usage, check_resources
from storage import ExternalStorage, StorageConfig


class StorageTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.mount = self.root / "mounted"
        self.artifacts = self.mount / "DarkVessels"
        self.artifacts.mkdir(parents=True)
        self.config = StorageConfig(self.mount, self.artifacts, "expected-uuid")
        mount_check = patch("storage._is_mount", side_effect=lambda path: path == self.mount)
        mount_check.start()
        self.addCleanup(mount_check.stop)
        self.info = {"mount": self.mount, "uuid": "expected-uuid", "filesystem": "exfat",
                     "internal": False, "read_only": False, "block_size": 131072}

    def storage(self):
        return ExternalStorage(self.config, inspect=lambda path: self.info)

    def test_wrong_volume_and_missing_root_fail_before_writes(self):
        self.info["uuid"] = "replacement"
        with self.assertRaises(BudgetError), self.storage():
            pass
        self.info["uuid"] = "expected-uuid"
        self.artifacts.rename(self.mount / "detached")
        with self.assertRaises(BudgetError), self.storage():
            pass
        self.assertFalse(self.artifacts.exists())

    def test_mid_run_replacement_cannot_become_a_fallback_path(self):
        with self.storage() as storage:
            storage.write(("outputs","one.dat"), b"kept")
            self.artifacts.rename(self.mount / "detached")
            self.artifacts.mkdir()
            with self.assertRaises(BudgetError):
                storage.write(("outputs","two.dat"), b"must not be written")
        self.assertEqual(list(self.artifacts.iterdir()), [])
        self.assertEqual((self.mount / "detached/outputs/one.dat").read_bytes(), b"kept")

    def test_create_and_verify_files_without_overwrite_or_path_escape(self):
        with self.storage() as storage:
            storage.write(("datasets","example.bin"), b"sample")
            self.assertEqual(storage.read(("datasets","example.bin"), 6), b"sample")
            with self.assertRaises(BudgetError):
                storage.read(("datasets","example.bin"), 5)
            with self.assertRaises(OSError):
                storage.write(("datasets","example.bin"), b"replacement")
            with self.assertRaises(BudgetError):
                storage.write(("datasets","..","outside"), b"escape")

    def test_symlink_directory_cannot_redirect_writes(self):
        outside = self.root / "outside"
        outside.mkdir()
        (self.artifacts / "outputs").symlink_to(outside, target_is_directory=True)
        with self.storage() as storage:
            with self.assertRaises(OSError):
                storage.write(("outputs","one.dat"), b"escape")
        self.assertEqual(list(outside.iterdir()), [])

    def test_disk_reserve_and_cap_include_both_copies_and_temp_space(self):
        room = Resources(FREE_RESERVE + 100, disk_bytes=DISK_CAP - 100)
        check_resources(room, external=ExternalResources(1000, 40), pending_disk=10, pending_external=50)
        for kwargs in (
            {"external": ExternalResources(1000, 41), "pending_disk": 10, "pending_external": 50},
            {"external": ExternalResources(1000, 0), "pending_disk": 101},
            {"external": ExternalResources(49, 0), "pending_external": 50},
            {"pending_external": 1},
        ):
            with self.subTest(kwargs=kwargs), self.assertRaises(BudgetError):
                check_resources(room, **kwargs)

    def test_fresh_approved_attempt_keeps_historical_charges(self):
        ledger = Ledger(self.root / "ledger.sqlite")
        obs = Resources(FREE_RESERVE + 1_000_000)
        ledger.reserve("original","compatibility",Usage(requests=3,process=1,patches=("p",),inbound=4_521_984),obs)
        ledger.settle("original",Usage(requests=1,inbound=2091))
        with self.assertRaises(BudgetError):
            ledger.reserve("unapproved","compatibility",Usage(requests=3,process=1,patches=("p",),inbound=4_521_984),obs)
        ledger.reserve("fresh","compatibility",Usage(requests=3,process=1,patches=("p",),inbound=4_521_984),obs,
                       retry_of="original",external=ExternalResources(1000,10),pending_external=120)
        ledger.settle("fresh",Usage(requests=3,process=1,patches=("p",),inbound=100))
        self.assertEqual(ledger.usage("compatibility"),Usage(requests=4,process=1,patches=("p",),inbound=2191))
        with self.assertRaises(BudgetError):
            ledger.reserve("second","compatibility",Usage(requests=3,process=1),obs,retry_of="original")

    def test_fresh_approval_cannot_repeat_an_imagery_attempt(self):
        ledger = Ledger(self.root / "ledger.sqlite")
        obs = Resources(FREE_RESERVE + 1_000_000)
        ledger.reserve("original","compatibility",Usage(requests=3,process=1),obs)
        ledger.settle("original",Usage(requests=1,process=1))
        with self.assertRaises(BudgetError):
            ledger.reserve("fresh","compatibility",Usage(requests=3,process=1),obs,retry_of="original")
