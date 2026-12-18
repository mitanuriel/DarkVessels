import json
import tempfile
import re
import unittest
from pathlib import Path
from unittest.mock import patch

import fixture as f


class FixtureTests(unittest.TestCase):
    def setUp(self):
        self.live = {"status": "healthy", "components": {}}
        self.ready = {"status": "healthy", "components": {"database": "healthy", "worker": "healthy"}}

    def test_strict_health(self):
        f.health("/health/live", self.live)
        f.health("/health/ready", self.ready)
        for obj in [self.live, dict(self.ready, extra="dummy"), dict(self.ready, components={"worker": "degraded"})]:
            with self.assertRaises(ValueError):
                f.health("/health/ready", obj)

    @patch("fixture.time.sleep")
    @patch("fixture.fetch")
    def test_retry_boundary(self, fetch, sleep):
        fetch.side_effect = [None] * 29 + [self.ready]
        f.wait("/health/ready")
        self.assertEqual(fetch.call_count, 30)
        fetch.side_effect = [None] * 30
        with self.assertRaises(TimeoutError):
            f.wait("/health/ready")

    @patch("fixture.HTTPConnection")
    def test_redirect_is_terminal(self, connection):
        client = connection.return_value
        client.getresponse.return_value.status = 302
        with self.assertRaises(ValueError):
            f.wait("/health/live")
        self.assertEqual(client.request.call_count, 1)
        connection.assert_called_once_with("127.0.0.1", 5055, timeout=3)

    def test_scope(self):
        entries = [f.entry(path, [], json.dumps(body)) for path, body in zip(f.PATHS, [self.live, self.ready])]
        f.validate(entries)
        for invalid in [[], entries[:1], entries * 2, [entries[0]] * 2]:
            with self.assertRaises(ValueError):
                f.validate(invalid)
        for key, value in [("method", "POST"), ("url", f.ORIGIN + "/health/live?q=1"),
                           ("url", "https://example.invalid/health/live"), ("url", f.ORIGIN + "/other")]:
            with self.assertRaises(ValueError), patch.dict(entries[0]["request"], {key: value}):
                f.validate(entries)

    def test_summary(self):
        instance = {"uri": f.ORIGIN + "/health/live", "method": "GET", "evidence": "dummy"}
        alert = {"pluginid": "10036", "riskcode": "1", "instances": [instance]}
        report = {"@version": "2.17.0", "site": [{"@name": f.ORIGIN, "alerts": [alert]}]}
        result = f.summary(report)
        self.assertNotIn("dummy", json.dumps(result))
        self.assertEqual(result["/health/live"]["low"]["10036"], 1)
        self.assertEqual(result["/health/ready"]["total"], 0)
        for key, value in [("riskcode", "-1"), ("pluginid", "dummy"), ("instances", [])]:
            with self.assertRaises(ValueError), patch.dict(alert, {key: value}):
                f.summary(report)
        with self.assertRaises(ValueError):
            f.summary({})

    def test_offline_control_required(self):
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp)
            out = path / "public.json"
            clean = {"@version": "2.17.0", "site": []}
            for sample in ["fixture", "control"]:
                (path / (sample + ".json")).write_text(json.dumps(clean))
            with self.assertRaises(ValueError):
                f.publish(path, out)
            self.assertFalse(out.exists())

    def test_isolation(self):
        config = {"services": {}, "networks": {"data": {"internal": True}, "egress": {"internal": True}}}
        for name in ("web", "worker", "migrator", "postgis"):
            config["services"][name] = {
                "networks": {"data": {}},
                "environment": {"SourcePolicy__Mode": "Fixture", "SourcePolicy__LiveEnabled": "false"}}
        web = config["services"]["web"]
        port = {"host_ip": "127.0.0.1", "target": 8080, "published": "5055"}
        web["ports"] = [port]
        f.check_config(config)
        for obj, change in [(port, {"host_ip": "0.0.0.0"}), (web["environment"], {"SourcePolicy__LiveEnabled": "true"}),
                            (config["networks"]["egress"], {"internal": False})]:
            with self.assertRaises(ValueError), patch.dict(obj, change):
                f.check_config(config)

    def test_passive_plan(self):
        plan = Path("scripts/dynamic-analysis/plan.yaml").read_text()
        self.assertEqual(re.findall(r"^  - type: (.+)$", plan, re.M), ["import", "passiveScan-wait", "report"])
        self.assertIn("type: har", plan)
        self.assertNotIn("sendRequests: true", plan)
        self.assertIn("maxDuration: 2", plan)
        self.assertIn("stats.exim.import.automation.message", plan)
        run = Path("scripts/dynamic-analysis/run.sh").read_text()
        self.assertIn("--network none --user zap", run)
        self.assertIn("down -v --remove-orphans", run)

    def test_workflow(self):
        workflow = Path(".github/workflows/dynamic-analysis.yml").read_text()
        ci = Path(".github/workflows/ci.yml").read_text()
        self.assertEqual(workflow.split("on:\n", 1)[1].split("concurrency:")[0],
                         ci.split("on:\n", 1)[1].split("concurrency:")[0])
        self.assertIn("github.event_name != 'workflow_dispatch' || github.ref == 'refs/heads/develop'", workflow)
        self.assertNotRegex(workflow, r"secrets\.|pull_request_target|continue-on-error")
        for action in re.findall(r"uses: (\S+)", workflow):
            self.assertRegex(action, r"^actions/(checkout|upload-artifact)@[a-f0-9]{40}$")
        self.assertIn("if: always()", workflow)
        self.assertIn("retention-days: 7", workflow)
        self.assertIn("if-no-files-found: error", workflow)


if __name__ == "__main__":
    unittest.main()
