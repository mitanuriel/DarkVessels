"""Validate the standalone Compose contract without starting Docker or reading .env."""
from ipaddress import ip_address, ip_network
import json
import os
from pathlib import Path
import subprocess

root = Path(__file__).resolve().parents[1]
env = {"PATH": os.environ["PATH"], "HOME": os.environ["HOME"],
       "DV_HOST": "vessels.invalid", "DV_DB_ADMIN": "synthetic-admin",
       "DV_DB_RUNTIME": "synthetic-app", "DV_DB_MIGRATION": "synthetic-migration",
       "DV_WEB_IMAGE": "test/web:v1", "DV_WORKER_IMAGE": "test/worker:v1",
       "DV_POSTGIS_IMAGE": "test/postgis:v1", "DV_MIGRATOR_IMAGE": "test/migrator:v1"}
command = ["docker", "compose", "--env-file", "/dev/null", "-f", "compose.production.yml",
           "--profile", "maintenance", "config", "--format", "json"]
result = subprocess.run(command, cwd=root, env=env, check=True, stdout=subprocess.PIPE)
config = json.loads(result.stdout)
services = config["services"]
assert config["name"] != "darkvessels"
assert set(services) == {"web", "worker", "migrator", "identity", "postgis", "proxy"}
for name, service in services.items():
    if name != "proxy":
        assert not service.get("ports")
    assert "build" not in service
    assert "DARKVESSELS_FIXTURE_PASSWORD" not in str(service)
    if name != "postgis":
        assert "synthetic-admin" not in str(service)
for name in ["web", "worker"]:
    service = services[name]
    assert service["read_only"]
    assert service["environment"]["SourcePolicy__LiveEnabled"] == "false"
    assert "synthetic-migration" not in str(service)
    assert "synthetic-app" in str(service)
for name in ["identity", "migrator"]:
    assert services[name]["profiles"] == ["maintenance"]
    assert services[name]["restart"] == "no"
web = services["web"]["environment"]
assert web["Deployment__Enabled"] == "true"
assert web["DemoRegistration__Enabled"] == web["FixtureIdentity__SeedEnabled"] == "false"
assert web["Deployment__TrustedProxy"] == services["proxy"]["networks"]["edge"]["ipv4_address"]
# Web starts before Caddy. Neither endpoint may take the other's address.
edge = ip_network(config["networks"]["edge"]["ipam"]["config"][0]["subnet"])
endpoints = set()
for name in ("web", "proxy"):
    address = (services[name]["networks"]["edge"] or {}).get("ipv4_address")
    assert address, f"{name} must have a reserved edge address"
    assert ip_address(address) in edge.hosts()
    assert address not in endpoints, "duplicate edge address"
    endpoints.add(address)
assert services["identity"]["image"] == services["web"]["image"]
assert services["identity"]["command"] == ["--migrate-identity"]
assert config["networks"]["data"]["internal"]
assert {p["published"] for p in services["proxy"]["ports"]} == {"80", "443"}
for key in env:
    if key.startswith("DV_"):
        missing = dict(env)
        del missing[key]
        assert subprocess.run(command, cwd=root, env=missing, capture_output=True).returncode != 0, key
print("Deployment Compose contract passed")
