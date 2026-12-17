"""Opt-in QA-MUT-01 pilot for a disposable POSIX worktree."""
import json
import os
import signal
import subprocess
import tempfile
import time
from collections import Counter
from pathlib import Path


def run_mutations(command, tests, env):
    start = time.monotonic()
    process = subprocess.Popen(command, cwd=tests, env=env, start_new_session=True)
    try:
        exit_code = process.wait(timeout=600)
        if exit_code:
            raise SystemExit(f"Stryker exited {exit_code}. No score.")
    except (subprocess.TimeoutExpired, KeyboardInterrupt):
        os.killpg(process.pid, signal.SIGKILL)
        process.wait()
        raise SystemExit("Interrupted or timed out. No score.")
    finally:
        print(f"Mutation elapsed {time.monotonic() - start:.1f}s")


def read_reports(output, domain, source):
    report, = output.rglob("mutation-report.json")
    html, = output.rglob("mutation-report.html")
    data = json.loads(report.read_text())
    mutated = [(name, file) for name, file in data["files"].items() if file["mutants"]]
    name, file = mutated[0] if len(mutated) == 1 else ("", {})
    if (Path(data["projectRoot"]) != domain or Path(name) != source
            or file["source"] != source.read_text()
            or "<html" not in html.read_text().lower()):
        raise SystemExit("Invalid report or scope. No score.")
    counts = Counter(m["status"] for m in file["mutants"])
    if not any(counts[s] for s in ("Killed", "Survived", "NoCoverage")):
        raise SystemExit("No usable mutants. No score.")
    return name, dict(counts), report, html


def main(root):
    tests = root / "tests/DarkVessels.Domain.Tests"
    domain = root / "src/DarkVessels.Domain"
    target = "Selections/DateRange.cs"
    scratch = root / "artifacts/date-range"
    scratch.mkdir(parents=True, exist_ok=True)
    config = scratch / "NuGet.Config"
    config.write_text('<configuration><packageSources><clear/>'
                      '<add key="nuget.org" value="https://api.nuget.org/v3/index.json"/>'
                      '</packageSources></configuration>')
    env = dict(os.environ, NUGET_HTTP_CACHE_PATH=str(scratch / "http"),
               RestoreConfigFile=str(config), NuGetAudit="true",
               DOTNET_CLI_TELEMETRY_OPTOUT="1")
    # Keep the tool outside cloud-synced Documents on macOS.
    version = "5.0.0"
    cache = Path.home() / ".cache/DarkVessels/date-range" / version
    tools = cache / "tools"
    stryker = tools / "dotnet-stryker"

    def dotnet(*args, **extra):
        subprocess.run(["dotnet", *args], cwd=tests, check=True, env={**env, **extra})

    dotnet("--version")
    if not stryker.exists():
        dotnet("tool", "install", "dotnet-stryker", "--version", version,
               "--tool-path", tools, "--configfile", config,
               NUGET_PACKAGES=str(cache / "packages"))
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
    run_mutations(command, tests, env)
    try:
        result = read_reports(output, domain, domain / target)
    except (OSError, ValueError, KeyError, TypeError, AttributeError) as error:
        raise SystemExit("Invalid report. No score.") from error
    print(*result, sep="\n")


if __name__ == "__main__":
    main(Path(__file__).resolve().parents[1])
