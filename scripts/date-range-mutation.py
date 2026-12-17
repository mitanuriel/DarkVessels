"""Opt-in QA-MUT-01 pilot for a disposable POSIX worktree."""
import json
import os
import signal
import subprocess
import tempfile
import time
from collections import Counter
from pathlib import Path

root = Path(__file__).resolve().parents[1]
tests = root / "tests/DarkVessels.Domain.Tests"
domain = root / "src/DarkVessels.Domain"
target = "Selections/DateRange.cs"
scratch = root / "artifacts/date-range"
scratch.mkdir(parents=True, exist_ok=True)
config = scratch / "NuGet.Config"
config.write_text('<configuration><packageSources><clear/>'
                  '<add key="nuget.org" value="https://api.nuget.org/v3/index.json"/>'
                  '</packageSources></configuration>')
os.environ.update(NUGET_HTTP_CACHE_PATH=str(scratch / "http"),
                  RestoreConfigFile=str(config), NuGetAudit="true",
                  DOTNET_CLI_TELEMETRY_OPTOUT="1")
# Keep the tool outside cloud-synced Documents on macOS.
version = "5.0.0"
cache = Path.home() / ".cache/DarkVessels/date-range" / version
tools = cache / "tools"
stryker = tools / "dotnet-stryker"


def dotnet(*args, **kwargs):
    subprocess.run(["dotnet", *args], cwd=tests, check=True, **kwargs)


dotnet("--version")
if not stryker.exists():
    dotnet("tool", "install", "dotnet-stryker", "--version", version,
           "--tool-path", tools, "--configfile", config,
           env=dict(os.environ, NUGET_PACKAGES=str(cache / "packages")))
if not (tools / ".store/dotnet-stryker" / version).is_dir():
    raise SystemExit("Unexpected local tool version. Check the versioned tool cache.")

dotnet("restore", "--configfile", config)
dotnet("test", "-c", "Release", "--no-restore")
output = Path(tempfile.mkdtemp(dir=scratch, prefix="run-"))
print(f"Stryker.NET {version} → {output}", flush=True)
command = [stryker, "--skip-version-check", "--test-runner", "vstest",
           "--configuration", "Release", "--concurrency", "1",
           "--mutate", target, "--break-at", "0", "--break-on-initial-test-failure",
           "--reporter", "json", "--reporter", "html", "--output", output]
start = time.monotonic()
process = subprocess.Popen(command, cwd=tests, start_new_session=True)
try:
    if process.wait(timeout=600):
        raise SystemExit(f"Stryker exited {process.returncode}. No score.")
except (subprocess.TimeoutExpired, KeyboardInterrupt):
    os.killpg(process.pid, signal.SIGKILL)
    process.wait()
    raise SystemExit("Interrupted or timed out. No score.")
finally:
    print(f"Mutation elapsed {time.monotonic() - start:.1f}s")

report, = output.rglob("mutation-report.json")
html, = output.rglob("mutation-report.html")
data = json.loads(report.read_text())
mutated = [(name, file) for name, file in data["files"].items() if file["mutants"]]
name, file = mutated[0] if len(mutated) == 1 else ("", {})
if (Path(data["projectRoot"]) != domain or Path(name) != domain / target
        or file["source"] != (domain / target).read_text()
        or "<html" not in html.read_text().lower()):
    raise SystemExit("Invalid report or scope. No score.")
counts = Counter(m["status"] for m in file["mutants"])
if not any(counts[s] for s in ("Killed", "Survived", "NoCoverage")):
    raise SystemExit("No usable mutants. No score.")
print(name, dict(counts), report, html, sep="\n")
