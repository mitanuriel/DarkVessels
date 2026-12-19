#!/usr/bin/env bash
# Use a dedicated test engine or an ephemeral CI runner. No public ports.
set -euo pipefail
umask 077
work=$(mktemp -d)
export DV_CONFIG="$work/test.env" DV_IMAGES="$work/images.env" DV_CA="$work/root.crt"
export DV_PROJECT="dv-test-$(openssl rand -hex 6)"
{
    echo DV_HOST=localhost
    for role in ADMIN RUNTIME MIGRATION; do echo "DV_DB_$role=$(openssl rand -hex 32)"; done
} >"$DV_CONFIG"
printf 'DV_WEB_IMAGE=%s\nDV_WORKER_IMAGE=%s\nDV_MIGRATOR_IMAGE=%s\nDV_POSTGIS_IMAGE=%s\n' \
    "${1:?}" "${2:?}" "${3:?}" "${4:?}" >"$DV_IMAGES"
source deploy/stack.sh
cleanup() {
    dc down --volumes --timeout 15
    rm -rf "$work"
}
dc config --format json | jq -e '[.services[].ports[]?] | length == 2 and all(.[]; .host_ip == "127.0.0.1")' >/dev/null
trap cleanup EXIT
db_start
migrate
migrate
start_app
for _ in {1..30}; do
    if dc exec -T proxy cat /data/caddy/pki/authorities/local/root.crt >"$DV_CA" 2>/dev/null; then break; fi
    sleep 2
done
health
[[ $(curl --noproxy '*' -sS --cacert "$DV_CA" -o /dev/null -w '%{http_code}' https://localhost:18443/account/register) == 404 ]]
