import json
import tempfile
import re
import unittest
from pathlib import Path
from unittest.mock import patch

import sys
sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "scripts/dynamic-analysis"))
try:
    import fixture as f
finally:
    sys.path.pop(0)


ROUTES = ("/health/live", "/health/ready", "/", "/account/login", "/account/register")
HTML = [("Content-Type", "text/html"), ("Cache-Control", "no-cache, no-store")]
FORM = ('<form method="post"><input type="password" autocomplete="current-password">'
        '<input type="hidden" name="__RequestVerificationToken" value="private"></form>')
PAGES = ['<section id="home-map"></section>', FORM, FORM.replace("current-", "new-")]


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
        connection.assert_called_once_with("127.0.0.1", 8080, timeout=3)

    def test_scope(self):
        entries = [f.entry(path, [("Content-Type", "application/json")], json.dumps(body)) for path, body in zip(f.PATHS, [self.live, self.ready])]
        entries.extend(f.entry(path, HTML, page) for path, page in zip(ROUTES[2:], PAGES))
        f.validate(entries)
        for invalid in [[], entries[:1], entries * 2, [entries[0]] * 2]:
            with self.assertRaises(ValueError):
                f.validate(invalid)
        for key, value in [("method", "POST"), ("url", f.ORIGIN + "/health/live?q=1"),
                           ("url", "https://example.invalid/health/live"), ("url", f.ORIGIN + "/other")]:
            with self.assertRaises(ValueError), patch.dict(entries[0]["request"], {key: value}):
                f.validate(entries)

    def test_page_and_api_boundaries(self):
        for path, headers, body in [
            ("/account/login", HTML, FORM.replace("hidden", "text")),
            ("/account/login", HTML, FORM.replace("private", "")),
            ("/account/login", HTML, FORM.replace("post", "get")),
            ("/account/login", HTML[:1], FORM),
            ("/account/register", HTML, FORM),
            ("/", HTML, FORM),
            ("/", HTML, PAGES[0] + " " * 65536),
            ("/", [("Content-Type", "application/json")], PAGES[0]),
            ("/health/live", [("Content-Type", "application/json"), ("Set-Cookie", "private")], json.dumps(self.live)),
        ]:
            with self.subTest(path=path), self.assertRaises(ValueError):
                f.check_response(path, headers, body)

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
        f.check_config(config)
        for obj, change in [(web, {"ports": [{"host_ip": "0.0.0.0"}]}), (web["environment"], {"SourcePolicy__LiveEnabled": "true"}),
                            (config["networks"]["egress"], {"internal": False})]:
            with self.assertRaises(ValueError), patch.dict(obj, change):
                f.check_config(config)

    def test_passive_plan(self):
        plan = Path("scripts/dynamic-analysis/plan.yaml").read_text()
        self.assertEqual(re.findall(r"^  - type: (.+)$", plan, re.M), ["import", "passiveScan-wait", "report"])
        self.assertIn("type: har", plan)
        self.assertIn("value: 5", plan)
        self.assertNotIn("sendRequests: true", plan)
        self.assertIn("maxDuration: 2", plan)
        self.assertIn("stats.exim.import.automation.message", plan)
        run = Path("scripts/dynamic-analysis/run.sh").read_text()
        self.assertIn("--network none --user zap", run)
        self.assertIn("down -v --remove-orphans", run)

    @patch("fixture.HTTPConnection")
    def test_capture_is_fresh_and_private(self, connection):
        from unittest.mock import Mock
        client = connection.return_value
        responses = []
        for body in [self.live, self.ready] * 2:
            response = Mock(status=200)
            response.getheaders.return_value = [("Content-Type", "application/json")]
            response.read.return_value = json.dumps(body).encode()
            responses.append(response)
        for page in PAGES:
            response = Mock(status=200)
            response.getheaders.return_value = HTML
            response.read.return_value = page.encode()
            responses.append(response)
        client.getresponse.side_effect = responses
        with tempfile.TemporaryDirectory() as temp:
            path = Path(temp)
            f.capture(path)
            self.assertEqual(client.request.call_count, 7)
            self.assertEqual(client.close.call_count, 7)
            for name in ("fixture", "control"):
                entries = json.loads((path / (name + ".har")).read_text())["log"]["entries"]
                self.assertEqual([x["request"]["url"] for x in entries],
                                 [f.ORIGIN + route for route in ROUTES])
                self.assertEqual("Apache/" in json.dumps(entries), name == "control")

    @patch("fixture.HTTPConnection")
    def test_unavailable_or_invalid_response(self, connection):
        response = connection.return_value.getresponse.return_value
        response.status = 503
        self.assertIsNone(f.fetch("/health/ready"))
        with self.assertRaises(ValueError):
            f.fetch("/health/live")
        response.status = 200
        response.getheaders.return_value = [("Content-Type", "application/json")]
        for body in [b"invalid", b"a" * 4097, b"{}"]:
            response.read.return_value = body
            with self.assertRaises(ValueError):
                f.fetch("/health/live")

    @patch.dict("os.environ", GITHUB_EVENT_NAME="pull_request", GITHUB_SHA="a"*40,
                GITHUB_RUN_ID="123", GITHUB_RUN_ATTEMPT="1")
    def test_sanitised_publication(self):
        with tempfile.TemporaryDirectory() as temp:
            directory = Path(temp)
            output = directory / "public.json"
            instance = {"method": "GET", "uri": f.ORIGIN + "/health/live", "evidence": "dummy"}
            alert = {"instances": [instance], "pluginid": "10036", "riskcode": "1"}
            data = {"@version": "2.17.1", "site": [{"@name": f.ORIGIN, "alerts": [alert]}]}
            (directory / "control.json").write_text(json.dumps(data))
            high = dict(alert, riskcode="3", instances=[dict(instance, uri=f.ORIGIN + "/account/login")])
            for alerts, outcome in [([alert], "review"), ([], "clean"), ([high], "blocked")]:
                data["site"][0]["alerts"] = alerts
                (directory / "fixture.json").write_text(json.dumps(data))
                f.publish(directory, output)
                result = json.loads(output.read_text())
                self.assertEqual(result["outcome"], outcome)
                self.assertEqual(tuple(result["probes"]), ROUTES)
                if outcome == "blocked":
                    with self.assertRaises(ValueError):
                        f.gate(output)
                else:
                    f.gate(output)
                self.assertEqual(result["processed"], 5)
                result["probes"].pop("/")
                output.write_text(json.dumps(result))
                with self.assertRaises(ValueError):
                    f.gate(output)
                self.assertNotIn("dummy", output.read_text())
                self.assertNotIn("http:", output.read_text())

    def test_cli(self):
        import runpy
        from contextlib import redirect_stdout, redirect_stderr
        from io import StringIO
        with patch.object(sys, "argv", ["fixture.py", "image"]), redirect_stdout(StringIO()) as stdout:
            runpy.run_path(f.__file__, run_name="__main__")
            self.assertEqual(stdout.getvalue().strip(), f.IMAGE)
        with patch.object(sys, "argv", ["fixture.py", "unexpected"]), redirect_stderr(StringIO()):
            with self.assertRaises(SystemExit):
                runpy.run_path(f.__file__, run_name="__main__")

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
        self.assertLess(workflow.index("actions/upload-artifact"), workflow.index("fixture.py gate"))


if __name__ == "__main__":
    unittest.main()
