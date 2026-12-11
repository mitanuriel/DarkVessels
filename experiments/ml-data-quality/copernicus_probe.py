"""One bounded CDSE numerical input check using existing local credentials."""

import hashlib
import io
import json
import resource
import shutil
import signal
import ssl
import sys
import tarfile
import time
import urllib.error
import urllib.parse
import urllib.request
from datetime import datetime
from pathlib import Path

import certifi

from experiment import check_resources
from raster_probe import MODEL_REVISION, load_encoder, read_copernicus, repeated_embedding


WORKER_SECRETS_ID = "883a7690-fa14-4a6b-9c4d-58a9e2281c08"
IDENTITY = "https://identity.dataspace.copernicus.eu/auth/realms/CDSE/protocol/openid-connect/token"
CATALOG = "https://sh.dataspace.copernicus.eu/catalog/v1/search"
PROCESS = "https://sh.dataspace.copernicus.eu/process/v1"
MAX_RESPONSE = 4 * 1024**2
INTERSECTS = {
    "type": "Polygon",
    "coordinates": [[[10, 56], [10.01, 56], [10.01, 56.01], [10, 56.01], [10, 56]]],
}
BBOX = [562430, 6206850, 562910, 6207330]

EVALSCRIPT = """//VERSION=3
function setup() {
  return {
    input: ["VV", "VH", "dataMask"],
    mosaicking: Mosaicking.ORBIT,
    output: { id: "default", bands: 3, sampleType: SampleType.FLOAT32 }
  };
}
function evaluatePixel(samples) {
  const sample = samples.find(candidate => candidate.dataMask === 1);
  return sample ? [sample.VV, sample.VH, 1] : [0, 0, 0];
}
function updateOutputMetadata(scenes, inputMetadata, outputMetadata) {
  const products = [];
  for (const orbit of scenes.orbits || []) {
    for (const tile of orbit.tiles || []) {
      products.push({ id: tile.sentinel1ProductId, date: tile.date });
    }
  }
  outputMetadata.userData = { products };
}
"""


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *args, **kwargs):
        return None


def send(opener, url, payload, headers, cap, deadline):
    remaining = deadline - time.monotonic()
    if remaining <= 0:
        raise TimeoutError("Live sequence deadline reached")
    request = urllib.request.Request(url, data=payload, headers=headers, method="POST")
    with opener.open(request, timeout=min(remaining, 18)) as response:
        if int(response.headers.get("Content-Length", 0)) > cap:
            raise ValueError("Provider response exceeds its byte cap")
        chunks = bytearray()
        while len(chunks) <= cap:
            if time.monotonic() >= deadline:
                raise TimeoutError("Live sequence deadline reached")
            data = response.read1(min(64 * 1024, cap + 1 - len(chunks)))
            if not data:
                return bytes(chunks), response.headers.get_content_type()
            chunks.extend(data)
        raise ValueError("Provider response exceeds its byte cap")


def unpack(body, *, max_response=MAX_RESPONSE):
    with tarfile.open(fileobj=io.BytesIO(body), mode="r:") as archive:
        members = archive.getmembers()
        names = {member.name for member in members}
        if len(members) != 2 or names != {"default.tif", "userdata.json"}:
            raise ValueError("Unexpected Process archive contents")
        if any(not member.isfile() or not 0 < member.size <= max_response for member in members):
            raise ValueError("Invalid Process archive member")
        metadata = archive.extractfile("userdata.json").read(32 * 1024 + 1)
        if len(metadata) > 32 * 1024:
            raise ValueError("Process metadata exceeds its byte cap")
        return archive.extractfile("default.tif").read(), json.loads(metadata)


def acquisition_stamp(value):
    stamp = datetime.fromisoformat(value)
    if stamp.utcoffset() is None or stamp.utcoffset().total_seconds() != 0:
        raise ValueError("Expected UTC catalogue and Process timestamps")
    return stamp


def deadline_expired(*_):
    raise TimeoutError("Live sequence deadline reached")


def run(checkpoint):
    model_start = time.monotonic()
    model = load_encoder(checkpoint)
    model_load_seconds = time.monotonic() - model_start
    workspace_bytes = sum(
        p.stat().st_size for p in checkpoint.rglob("*") if p.is_file() and not p.is_symlink()
    )
    check_resources(workspace_bytes, MAX_RESPONSE, shutil.disk_usage(checkpoint).free,
                    resource.getrusage(resource.RUSAGE_SELF).ru_maxrss)
    secrets = Path.home() / ".microsoft" / "usersecrets" / WORKER_SECRETS_ID / "secrets.json"
    values = json.loads(secrets.read_text(encoding="utf-8-sig"))
    credentials = {
        "grant_type": "client_credentials",
        "client_id": values["Copernicus:ClientId"],
        "client_secret": values["Copernicus:ClientSecret"],
    }
    if not credentials["client_id"] or not credentials["client_secret"]:
        raise ValueError("Required existing CDSE OAuth credentials are absent")
    opener = urllib.request.build_opener(
        NoRedirect(), urllib.request.HTTPSHandler(context=ssl.create_default_context(cafile=certifi.where()))
    )
    acquisition_started = time.monotonic()
    deadline = acquisition_started + 60
    signal.signal(signal.SIGALRM, deadline_expired)
    signal.setitimer(signal.ITIMER_REAL, 60)
    token_payload = urllib.parse.urlencode(credentials).encode()
    token, _ = send(opener, IDENTITY, token_payload,
                    {"Content-Type": "application/x-www-form-urlencoded"}, 65536, deadline)
    headers = {
        "Authorization": "Bearer " + json.loads(token)["access_token"],
        "Content-Type": "application/json",
    }
    del credentials, values, token, token_payload
    print("CDSE OAuth passed.", flush=True)
    catalogue = {
        "collections": ["sentinel-1-grd"],
        "datetime": "2024-09-09T00:00:00Z/2024-10-09T23:59:59Z",
        "intersects": INTERSECTS,
        "filter": "sar:instrument_mode='IW' and s1:polarization='DV' and s1:resolution='HIGH'",
        "limit": 1,
        "fields": {
            "include": ["id", "collection", "properties.datetime", "properties.sar:instrument_mode",
                        "properties.s1:polarization", "properties.s1:resolution"],
            "exclude": ["geometry", "links", "assets"],
        },
    }
    raw_catalogue, _ = send(opener, CATALOG, json.dumps(catalogue).encode(), headers, 262144, deadline)
    features = json.loads(raw_catalogue)["features"]
    if len(features) != 1:
        raise ValueError("Catalogue did not return exactly one candidate")
    offer = features[0]
    fields = offer["properties"]
    if (offer["collection"], fields["sar:instrument_mode"], fields["s1:polarization"],
        fields["s1:resolution"]) != ("sentinel-1-grd", "IW", "DV", "HIGH"):
        raise ValueError("Catalogue candidate did not meet the approved product filters")
    source_id = offer["id"].removesuffix(".SAFE")
    timestamp = acquisition_stamp(fields["datetime"])
    day = timestamp.date().isoformat()
    if not "2024-09-09" <= day <= "2024-10-09":
        raise ValueError("Catalogue candidate fell outside the approved time window")
    print(f"CDSE catalogue passed for one acquisition on {day}.", flush=True)
    process = {
        "input": {
            "bounds": {"bbox": BBOX, "properties": {"crs": "http://www.opengis.net/def/crs/EPSG/0/32632"}},
            "data": [{
                "type": "sentinel-1-grd",
                "dataFilter": {
                    "timeRange": {"from": f"{day}T00:00:00Z", "to": f"{day}T23:59:59Z"},
                    "mosaickingOrder": "mostRecent", "resolution": "HIGH",
                    "acquisitionMode": "IW", "polarization": "DV",
                },
                "processing": {
                    "backCoeff": "GAMMA0_ELLIPSOID", "orthorectify": True, "demInstance": "COPERNICUS_30",
                },
            }],
        },
        "output": {"width": 48, "height": 48, "responses": [
            {"identifier": "default", "format": {"type": "image/tiff"}},
            {"identifier": "userdata", "format": {"type": "application/json"}},
        ]},
        "evalscript": EVALSCRIPT,
    }
    process_bytes = json.dumps(process).encode()
    raw, content_type = send(
        opener, PROCESS, process_bytes, {**headers, "Accept": "application/x-tar"}, MAX_RESPONSE, deadline
    )
    signal.setitimer(signal.ITIMER_REAL, 0)
    acquisition_seconds = time.monotonic() - acquisition_started
    if content_type != "application/x-tar":
        raise ValueError("Process response did not contain the expected image and metadata archive")
    raster, metadata = unpack(raw)
    sources = {
        (product["id"].removesuffix(".SAFE"), acquisition_stamp(product["date"]))
        for product in metadata["products"]
    }
    if sources != {(source_id, timestamp)}:
        raise ValueError("Process provenance did not exactly match the selected acquisition")
    bands, mask = read_copernicus(raster)
    result = repeated_embedding(model, bands, mask, timestamp.isoformat())
    usage = resource.getrusage(resource.RUSAGE_SELF)
    result.update({
        "stage": "ML-4", "acquisition_day": day, "model_revision": MODEL_REVISION,
        "assessment": "assessment_unavailable", "reason": "no_validated_classifier",
        "source_sha256": hashlib.sha256(source_id.encode()).hexdigest(),
        "raster_sha256": hashlib.sha256(raster).hexdigest(),
        "request_sha256": hashlib.sha256(process_bytes).hexdigest(),
        "response_bytes": len(raw), "acquisition_seconds": acquisition_seconds,
        "model_load_seconds": model_load_seconds, "peak_rss_bytes": usage.ru_maxrss,
        "user_cpu_seconds": usage.ru_utime, "system_cpu_seconds": usage.ru_stime,
    })
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    try:
        run(Path(sys.argv[1]).resolve())
    except urllib.error.HTTPError as error:
        print(f"CDSE request blocked by HTTP status {error.code}.", file=sys.stderr)
        sys.exit(1)
    except (KeyError, OSError, TypeError, ValueError, tarfile.TarError) as error:
        print(f"CDSE check unavailable ({type(error).__name__}).", file=sys.stderr)
        sys.exit(1)
