"""Install exactly the approved wheel closure from a pip resolution report."""

import hashlib
import json
import shutil
import subprocess
import sys
import tempfile
import time
import urllib.request
import zipfile
from pathlib import Path
from urllib.parse import urlparse


ENV_BUDGET = 1_200_000_000
WHEEL_BUDGET = 200_000_000
FREE_RESERVE = 25 * 1024**3


def main(run):
    start = time.monotonic()
    install = json.loads((run / "pip-plan.json").read_text())["install"]
    wheelhouse = run / "wheels"
    wheelhouse.mkdir(exist_ok=True)
    if any(wheelhouse.iterdir()):
        raise ValueError("Expected an empty experiment wheelhouse")
    downloaded = 0
    unpacked = 0
    lock = []
    for package in install:
        wheel = package["download_info"]
        url = urlparse(wheel["url"])
        if url.scheme != "https" or url.hostname != "files.pythonhosted.org":
            raise ValueError("Unexpected wheel origin")
        filename = Path(url.path).name
        if not filename.endswith(".whl"):
            raise ValueError("Expected a binary wheel")
        expected = wheel["archive_info"]["hashes"]["sha256"]
        target = wheelhouse / filename
        with urllib.request.urlopen(url.geturl(), timeout=20) as response:
            if urlparse(response.url).hostname != "files.pythonhosted.org":
                raise ValueError("Unexpected wheel redirect")
            size = int(response.headers["Content-Length"])
            if downloaded + size > WHEEL_BUDGET:
                raise ValueError("Wheel transfer exceeds resource allowance")
            digest = hashlib.sha256()
            remaining = size
            with target.open("xb") as output:
                while remaining:
                    if time.monotonic() - start > 240:
                        raise TimeoutError("Wheel download timed out")
                    chunk = response.read(min(remaining, 1024 * 1024))
                    if not chunk:
                        raise ValueError("Truncated wheel")
                    digest.update(chunk)
                    output.write(chunk)
                    remaining -= len(chunk)
        if digest.hexdigest() != expected:
            raise ValueError("Wheel checksum mismatch")
        downloaded += size
        with zipfile.ZipFile(target) as bundle:
            unpacked += sum(member.file_size for member in bundle.infolist())
        metadata = package["metadata"]
        lock.append(f"{metadata['name']}=={metadata['version']} --hash=sha256:{expected}")
    staged = sum(file.stat().st_size for file in (run / "venv").rglob("*") if file.is_file() and not file.is_symlink())
    peak_estimate = staged + downloaded + 2 * unpacked + 32_000_000
    if peak_estimate > ENV_BUDGET or shutil.disk_usage(run).free - peak_estimate < FREE_RESERVE:
        raise ValueError("Estimated peak installation storage exceeds the approved envelope")
    lockfile = run / "requirements.lock"
    lockfile.write_text("\n".join(sorted(lock, key=str.casefold)) + "\n")
    print(json.dumps({
        "wheels": len(install),
        "compressed_bytes": downloaded,
        "uncompressed_bytes": unpacked,
        "peak_estimate_bytes": peak_estimate,
    }), flush=True)
    with tempfile.TemporaryDirectory(dir=run) as scratch:
        import os
        environment = dict(os.environ, TMPDIR=scratch)
        subprocess.run(
            [sys.executable, "-m", "pip", "--isolated", "--disable-pip-version-check",
             "--no-cache-dir", "install", "--no-index", "--only-binary=:all:",
             "--require-hashes", "--find-links", str(wheelhouse), "-r", str(lockfile)],
            check=True, timeout=180, env=environment,
        )
    subprocess.run([sys.executable, "-m", "pip", "check"], check=True, timeout=20)


if __name__ == "__main__":
    main(Path(sys.argv[1]).resolve())
