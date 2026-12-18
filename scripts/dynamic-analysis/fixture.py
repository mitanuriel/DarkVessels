"""Collect the two local health responses and reduce offline ZAP reports."""
import json
import os
import re
import sys
import time
from datetime import datetime, timezone
from http.client import HTTPConnection
from pathlib import Path

ORIGIN = "http://127.0.0.1:5055"
PATHS = ("/health/live", "/health/ready")
RISKS = ("informational", "low", "medium", "high")
IMAGE = "ghcr.io/zaproxy/zaproxy@sha256:d0fa70b1d435b883ed66ab97f8b50a5406dc75e9fbaeef80a8884293c8f9437c"


def require(condition):
    if not condition:
        raise ValueError("invalid fixture or evidence")


def health(path, body):
    require(path in PATHS)
    components = {} if path == PATHS[0] else {"database": "healthy", "worker": "healthy"}
    require(body == {"status": "healthy", "components": components})


def fetch(path):
    require(path in PATHS)
    client = HTTPConnection("127.0.0.1", 5055, timeout=3)
    try:
        client.request("GET", path)
        response = client.getresponse()
        if response.status == 503 and path == PATHS[1]:
            return None
        require(response.status == 200 and response.headers.get_content_type() == "application/json")
        body = response.read(4097)
        require(len(body) <= 4096)
        health(path, json.loads(body))
        return entry(path, response.getheaders(), body.decode())
    finally:
        client.close()


def wait(path):
    end = time.monotonic() + 90
    for _ in range(30):
        if time.monotonic() + 3 > end:
            break
        try:
            if fetch(path) is not None:
                return
        except (ConnectionError, TimeoutError):
            pass
        time.sleep(2)
    raise TimeoutError("fixture unavailable")


def entry(path, headers, body):
    def fields(pairs):
        return [{"name": key, "value": val} for key, val in pairs]

    base = {"httpVersion": "HTTP/1.1", "cookies": [], "headersSize": -1}
    size = len(body.encode())
    return {
        "startedDateTime": datetime.now(timezone.utc).isoformat(timespec="milliseconds").replace("+00:00", "Z"),
        "time": 0, "cache": {}, "timings": {"send": 0, "wait": 0, "receive": 0},
        "request": dict(base, method="GET", url=ORIGIN + path, queryString=[], bodySize=0,
                        headers=fields([("Host", "127.0.0.1:5055"), ("Accept-Encoding", "identity")])),
        "response": dict(base, status=200, statusText="OK", headers=fields(headers),
                         content={"size": size, "mimeType": "application/json", "text": body},
                         redirectURL="", bodySize=size),
    }


def validate(entries):
    require(len(entries) == 2)
    for path, item in zip(PATHS, entries):
        response = item["response"]
        body = response["content"]["text"]
        health(path, json.loads(body))
        headers = [(h["name"], h["value"]) for h in response["headers"]]
        expected = entry(path, headers, body)
        expected["startedDateTime"] = item["startedDateTime"]
        require(item == expected)


def capture(directory):
    for path in PATHS:
        wait(path)
    samples = [fetch(path) for path in PATHS]
    require(None not in samples)
    # Independent offline control. Only the first response discloses a synthetic version.
    controls = []
    for path, components in zip(PATHS, [{}, {"database": "healthy", "worker": "healthy"}]):
        headers = [("Content-Type", "application/json"), ("X-Content-Type-Options", "nosniff")]
        if path == PATHS[0]:
            headers.append(("Server", "Apache/2.4.50"))
        controls.append(entry(path, headers, json.dumps({"status": "healthy", "components": components})))
    for name, entries in [("control", controls), ("fixture", samples)]:
        validate(entries)
        log = {"version": "1.2", "creator": {"name": "DarkVessels", "version": "1"}, "entries": entries}
        (directory / (name + ".har")).write_text(json.dumps({"log": log}))


def summary(report):
    require(isinstance(report, dict) and isinstance(report.get("@version"), str) and "site" in report)
    require(re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", report["@version"]))
    result = {path: dict({risk: {} for risk in RISKS}, total=0) for path in PATHS}
    sites = report["site"]
    require(isinstance(sites, list) and len(sites) <= 1)
    for site in sites:
        require(site["@name"] == ORIGIN and isinstance(site["alerts"], list))
        for alert in site["alerts"]:
            rule = alert["pluginid"]
            require(re.fullmatch(r"[0-9]{1,8}", rule) and alert["riskcode"] in ("0", "1", "2", "3"))
            risk = RISKS[int(alert["riskcode"])]
            require(isinstance(alert["instances"], list) and alert["instances"])
            for instance in alert["instances"]:
                require(instance["method"] == "GET" and instance["uri"] in [ORIGIN + p for p in PATHS])
                route = result[instance["uri"][len(ORIGIN):]]
                route[risk][rule] = route[risk].get(rule, 0) + 1
                route["total"] += 1
    return result


def publish(directory, destination):
    def read(name):
        return json.loads((directory / (name + ".json")).read_text())

    control = summary(read("control"))
    require("10036" in control[PATHS[0]]["low"] and "10036" not in control[PATHS[1]]["low"])
    report = read("fixture")
    counts = summary(report)
    total = sum(route["total"] for route in counts.values())
    event, sha = os.environ["GITHUB_EVENT_NAME"], os.environ["GITHUB_SHA"]
    require(event in ("push", "pull_request", "workflow_dispatch") and re.fullmatch("[a-f0-9]{40}", sha))
    safe = dict(event=event, sha=sha, run=int(os.environ["GITHUB_RUN_ID"]),
                attempt=int(os.environ["GITHUB_RUN_ATTEMPT"]), zap=report["@version"],
                bundledRulesImage=IMAGE, processed=2, probes=counts, outcome="review" if total else "clean")
    destination.write_text(json.dumps(safe, indent=2) + "\n")
    print(f"Processed two fixture probes. Advisory findings: {total}")


def check_config(config):
    require(set(config["services"]) == {"postgis", "worker", "web", "migrator"})
    require(set(config["networks"]) == {"egress", "data"})
    for network in config["networks"].values():
        require(network["internal"] is True and not network.get("external"))
    for name, service in config["services"].items():
        require(not service.get("network_mode") and set(service["networks"]) <= {"egress", "data"})
        if name in ("web", "worker"):
            env = service["environment"]
            require(env["SourcePolicy__Mode"] == "Fixture" and env["SourcePolicy__LiveEnabled"] == "false")
        if name == "web":
            port, = service["ports"]
            require((port["host_ip"], str(port["published"]), port["target"]) == ("127.0.0.1", "5055", 8080))
        else:
            require(not service.get("ports"))


if __name__ == "__main__":
    try:
        command, *args = sys.argv[1:]
        if command == "validate":
            check_config(json.load(sys.stdin))
        elif command == "capture":
            capture(Path(args[0]))
        elif command == "publish":
            publish(*map(Path, args))
        elif command == "image":
            print(IMAGE)
        else:
            raise ValueError
    except Exception:
        sys.exit("Fixture or analysis validation failed")
