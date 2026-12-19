# Isolated deployment rehearsal

[Operator procedure](release.md) · [Acceptance cases](../../specs/verification/acceptance-catalogue.md#deployment--change-007) · [Recorded results](../thesis/logbook.md#clean-vm-delivery-and-recovery)

Use two disposable Docker engines with Linux AMD64 support. Only one needs to run at a time. Never use an existing application, experimental or production engine. Reserve 127.0.0.1 ports 18080 and 18443. The test target must mount this checkout's deploy directory read-only at the same path. Use the reviewed Git revision on both sides. No provider credentials, external registry write access, or deployment keys are needed.

## Deliver the build

On the isolated builder, set DOCKER_CONTEXT explicitly. Use a private, absolute scratch directory outside Git on protected storage. Keep it until all comparisons finish. These examples use Bash with Docker Compose 2.24.4 or newer, jq, curl, OpenSSL, shasum and GnuPG.

```bash
set -euo pipefail
umask 077
work=$(mktemp -d)
export work
export DOCKER_DEFAULT_PLATFORM=linux/amd64
rev=$(git rev-parse HEAD)
tags=("local/web:$rev" "local/worker:$rev" "local/migrator:$rev" "local/postgis:$rev")
bash tests/release.sh
bash tests/release-gateway.sh
python3 tests/check-deployment.py
for app in web worker migrator; do
    docker build --platform linux/amd64 --target "$app" -t "local/$app:$rev" .
done
docker build --platform linux/amd64 -t "local/postgis:$rev" docker/postgis
bash scripts/verify-container-images.sh "${tags[@]}"
docker image inspect --format '{{.Id}} {{.Architecture}}' "${tags[@]}" >"$work/built.ids"
docker save -o "$work/delivery.tar" "${tags[@]}"
shasum -a 256 "$work/delivery.tar" >"$work/bundle.sha256"
```

Switch DOCKER_CONTEXT to the empty rehearsal VM in the same shell. Verify the context name and empty image, volume and container inventories. Use a trusted local copy of the archive. A checksum checks transport integrity. It cannot authenticate an untrusted release.

```bash
docker context show
test -z "$(docker ps -aq)"
test -z "$(docker volume ls -q)"
test -z "$(docker image ls -q)"
shasum -a 256 -c "$work/bundle.sha256"
docker load -i "$work/delivery.tar"
docker image inspect --format '{{.Id}} {{.Architecture}}' "${tags[@]}" >"$work/loaded.ids"
cmp "$work/built.ids" "$work/loaded.ids"
docker pull "$(awk '/image: caddy/{print $2}' compose.production.yml)"
export DV_CONFIG="$work/test.env" DV_IMAGES="$work/images.env" DV_CA="$work/root.crt"
export DV_PROJECT="dv-test-$(openssl rand -hex 6)" DV_PROBE_DIR="$work"
{
    echo DV_HOST=localhost
    for role in ADMIN RUNTIME MIGRATION; do echo "DV_DB_$role=$(openssl rand -hex 32)"; done
} >"$DV_CONFIG"
printf 'DV_REVISION=%s\nDV_WEB_IMAGE=%s\nDV_WORKER_IMAGE=%s\nDV_MIGRATOR_IMAGE=%s\nDV_POSTGIS_IMAGE=%s\n' \
    "$rev" "${tags[@]}" >"$DV_IMAGES"
source deploy/stack.sh
dc config --format json | jq -e '[.services[].ports[]?] | length == 2 and all(.[]; .host_ip == "127.0.0.1")'
db_start
migrate
dc exec -T postgis psql -U darkvessels -d darkvessels_identity -Atc 'select count(*) from "AspNetUsers";' | grep -Fx 0
for id in dvprobe dvother; do
    (printf 'C!9z'; openssl rand -hex 23) >"$work/$id.secret"
    dc run -T --no-deps --rm identity --create-account "$id" "org-$id" Buyer <"$work/$id.secret"
done
start_app
local_health() {
    for _ in {1..30}; do
        if dc exec -T proxy cat /data/caddy/pki/authorities/local/root.crt >"$DV_CA" 2>/dev/null; then break; fi
        sleep 2
    done
    health
}
local_health
```

## Browser and fault checks

The [optional browser probe](../../tests/DarkVessels.Web.IntegrationTests/Deployment/deployment-browser.cjs) uses an existing Playwright installation and its matching Chromium. Set DV_PLAYWRIGHT to the absolute package directory that exports chromium. Use Node 20 or newer. These are operator tools outside the application. Cache the exact two public assets referenced by the selection page in advance. Verify the asset-specific hashes against the reviewed Razor file. The browser validates the page's integrity attributes, pins the loopback certificate after validating it against the disposable CA, and blocks outgoing requests including map tiles. Keep the synthetic password files and saved browser session private.

```bash
for ext in js css; do
    curl -fsS --max-time 25 "https://cdn.jsdelivr.net/npm/leaflet@1.9.4/dist/leaflet.$ext" -o "$work/leaflet.$ext"
    digest=$(openssl dgst -sha256 -binary "$work/leaflet.$ext" | openssl base64 -A)
    grep -F "sha256-$digest" src/DarkVessels.Web/Pages/Selections/New.cshtml
done
node tests/DarkVessels.Web.IntegrationTests/Deployment/deployment-browser.cjs create
node tests/DarkVessels.Web.IntegrationTests/Deployment/deployment-browser.cjs verify
```

Run create once on empty accounts. Verify reopens the existing result with a fresh login and the original cookie. The second Buyer tests alternative GeoJSON input as far as the purchase page without confirming another order. If the CDN is unavailable, the demo button needs Leaflet. Use Alternative area input with the fixture polygon, Sentinel-1 and the inclusive dates 2024-09-09 to 2024-10-09. Map tiles require a separate online check.

```json
{"type":"Polygon","coordinates":[[[10,56],[10.01,56],[10.01,56.01],[10,56.01],[10,56]]]}
```

1. Try a missing candidate with `DV_MIGRATOR_IMAGE=local/migrator:absent dc run --no-deps --rm --pull never -T migrator` in a separate shell with the rehearsal variables and helper loaded. Expect failure. Compare the Web container ID before and after and repeat health checks.
2. Run `dc stop worker`, wait 65 seconds and check both endpoints with `curl --noproxy '*' --cacert "$DV_CA" -sS -o /dev/null -w '%{http_code}' https://localhost:18443/health/ready` and the corresponding /health/live URL. Expect 503 and 200 respectively. Run `dc start worker` and `health`.
3. Run `dc stop postgis` and repeat both endpoint checks. After `dc start postgis`, wait for the database with `db_start`. Restart Web and Worker using `dc restart web worker` to discard failed connections. Wait for `health`, then run the browser probe in verify mode. Do not rely on readiness alone. Keep public traffic paused during any equivalent maintenance. Never automatically resubmit an interrupted purchase. Check My orders first.
4. Stop and start only the disposable VM. Without manually starting containers, time recovery until health succeeds. Verify the same browser session and saved order. Record startup errors separately from steady-state health.

## Restore and compare

Use an isolated test GPG key and home directory. Set GNUPGHOME to that private directory and FINGERPRINT to the full 40-character synthetic recipient fingerprint. Keep both plaintext and encrypted test artifacts on protected storage. Save a fingerprint of each synthetic record while writes are paused.

```bash
snapshot() {
    for relation in purchase_orders investigation_results; do
        dc exec -T postgis psql -X -U darkvessels -d darkvessels -At -v ON_ERROR_STOP=1 \
            -c "select count(*) from $relation" | grep -Fx 1 >&2
        dc exec -T postgis psql -X -U darkvessels -d darkvessels -At -v ON_ERROR_STOP=1 \
            -c "select row_to_json(t) from $relation t" | shasum -a 256
    done
}
dc stop proxy web worker
snapshot >"$work/before"
bash deploy/archive.sh "$FINGERPRINT" >"$work/backup.gpg"
receipt=$(shasum -a 256 "$work/backup.gpg" | awk '{print $1}')
migrate
snapshot >"$work/repeated"
cmp "$work/before" "$work/repeated"
dc down
db_start
start_app
local_health
node tests/DarkVessels.Web.IntegrationTests/Deployment/deployment-browser.cjs verify
dc down
export DV_PROJECT="dv-test-restore-$(openssl rand -hex 6)"
bash deploy/restore.sh "$work/backup.gpg" "$receipt"
start_app
local_health
node tests/DarkVessels.Web.IntegrationTests/Deployment/deployment-browser.cjs verify
snapshot >"$work/restored"
cmp "$work/before" "$work/restored"
```

Record timings through restoration, HTTPS and browser checks separately. Keep the old volumes intact until comparisons pass. Record failed tests and remaining gaps. Remove only the two disposable engines and their private scratch data when finished. Do not commit any credentials, browser state, private keys, dumps or raw logs.
