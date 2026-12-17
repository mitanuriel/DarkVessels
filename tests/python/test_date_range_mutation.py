"""Exercise the local pilot without running dotnet or Stryker."""
import json
import os
import runpy
import signal
import subprocess
import tempfile
import unittest
from contextlib import redirect_stdout
from io import StringIO
from pathlib import Path
from unittest.mock import Mock, call, patch

SCRIPT = Path(__file__).resolve().parents[2] / "scripts/date-range-mutation.py"


class PilotTests(unittest.TestCase):
    def setUp(self):
        work = tempfile.TemporaryDirectory()
        self.addCleanup(work.cleanup)
        self.root = Path(work.name).resolve()
        self.domain = self.root / "src/DarkVessels.Domain"
        self.source = self.domain / "Selections/DateRange.cs"
        self.source.parent.mkdir(parents=True)
        self.source.write_text("class DateRange {}")
        self.tools = self.root / ".cache/DarkVessels/date-range/5.0.0/tools"
        (self.tools / ".store/dotnet-stryker/5.0.0").mkdir(parents=True)
        (self.tools / "dotnet-stryker").touch()
        self.file = {"source": self.source.read_text(),
                     "mutants": [{"status": "Killed"}, {"status": "Survived"}]}
        self.files = {str(self.source): self.file, "Other.cs": {"mutants": []}}
        self.process = Mock(pid=1234)
        self.process.wait.return_value = 0
        self.dotnet = Mock()
        self.launch = Mock(side_effect=self.write_reports)
        self.kill = Mock()

    def write_reports(self, command, **kwargs):
        reports = command[command.index("--output") + 1] / "reports"
        reports.mkdir()
        (reports / "mutation-report.html").write_text("<html></html>")
        (reports / "mutation-report.json").write_text(json.dumps(
            {"projectRoot": str(self.domain), "files": self.files}))
        return self.process

    def pilot(self):
        with patch.dict(os.environ), patch.object(Path, "home", return_value=self.root), \
                patch("subprocess.run", self.dotnet), patch("subprocess.Popen", self.launch), \
                patch("os.killpg", self.kill), redirect_stdout(StringIO()) as output:
            runpy.run_path(str(SCRIPT))["main"](self.root)
        return output.getvalue()

    def test_scoped_run_uses_cached_tool_and_counts_statuses(self):
        output = self.pilot()
        self.assertIn("'Killed': 1", output)
        self.assertIn("'Survived': 1", output)
        self.assertEqual([c.args[0][1] for c in self.dotnet.call_args_list],
                         ["--version", "restore", "test"])
        command = self.launch.call_args.args[0]
        self.assertEqual(command[0], self.tools / "dotnet-stryker")
        self.assertEqual(command[command.index("--mutate") + 1], "Selections/DateRange.cs")
        self.assertEqual(command[command.index("--concurrency") + 1], "1")
        self.assertTrue(self.launch.call_args.kwargs["start_new_session"])
        self.process.wait.assert_called_once_with(timeout=600)

    def test_first_run_installs_only_pinned_local_tool(self):
        (self.tools / "dotnet-stryker").unlink()
        self.pilot()
        install = self.dotnet.call_args_list[1].args[0]
        self.assertEqual(install[:7], ["dotnet", "tool", "install", "dotnet-stryker",
                                      "--version", "5.0.0", "--tool-path"])
        self.assertEqual(install[7], self.tools)
        self.assertIn("https://api.nuget.org/v3/index.json", install[-1].read_text())

    def test_wrong_version_prevents_launch(self):
        (self.tools / ".store/dotnet-stryker/5.0.0").rmdir()
        with self.assertRaisesRegex(SystemExit, "Unexpected local tool version"):
            self.pilot()
        self.launch.assert_not_called()

    def test_failed_baseline_prevents_mutation(self):
        self.dotnet.side_effect = [None, None, subprocess.CalledProcessError(1, "test")]
        with self.assertRaises(subprocess.CalledProcessError):
            self.pilot()
        self.launch.assert_not_called()

    def test_timeout_stops_only_the_pilot_process_group(self):
        self.process.wait.side_effect = [subprocess.TimeoutExpired("stryker", 600), -9]
        with self.assertRaisesRegex(SystemExit, "timed out"):
            self.pilot()
        self.kill.assert_called_once_with(self.process.pid, signal.SIGKILL)
        self.assertEqual(self.process.wait.call_args_list, [call(timeout=600), call()])

    def test_failed_process_rejects_even_valid_looking_reports(self):
        self.process.wait.return_value = 1
        with self.assertRaisesRegex(SystemExit, "exited 1"):
            self.pilot()

    def test_rejects_another_mutated_file(self):
        self.files["Other.cs"] = self.file
        with self.assertRaisesRegex(SystemExit, "Invalid report"):
            self.pilot()

    def test_rejects_stale_source(self):
        self.file["source"] = "old version"
        with self.assertRaisesRegex(SystemExit, "Invalid report"):
            self.pilot()

    def test_rejects_ignored_only_report(self):
        self.file["mutants"] = [{"status": "Ignored"}]
        with self.assertRaisesRegex(SystemExit, "No usable mutants"):
            self.pilot()

    def test_missing_reports_stop_without_a_score(self):
        self.launch.side_effect = None
        self.launch.return_value = self.process
        with self.assertRaisesRegex(SystemExit, "Invalid report"):
            self.pilot()
