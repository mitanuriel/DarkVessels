#!/usr/bin/env bash
# Shared commands for a release checkout. Images and host configuration are separate.
set -euo pipefail
umask 077
cd "$(dirname "${BASH_SOURCE[0]}")/.."
: "${DV_PROJECT:?}" "${DV_CONFIG:?}" "${DV_IMAGES:?}"
unset DV_WEB_IMAGE DV_WORKER_IMAGE DV_POSTGIS_IMAGE DV_MIGRATOR_IMAGE DV_HOST DV_DB_RUNTIME DV_DB_MIGRATION DV_DB_ADMIN
dc() {
    local files=(-f compose.production.yml)
    if [[ $DV_PROJECT == dv-test-* ]]; then files+=(-f deploy/rehearse.yml); fi
    docker compose -p "$DV_PROJECT" --env-file "$DV_CONFIG" --env-file "$DV_IMAGES" \
        "${files[@]}" --profile maintenance "$@"
}
db_start() {
    dc up -d --wait --wait-timeout 120 --no-build --pull never postgis
}
db_grants() {
    dc exec -T postgis psql -X -v ON_ERROR_STOP=1 -U darkvessels -d darkvessels < deploy/grants.sql
}
migrate() {
    dc run --rm --no-deps -T migrator </dev/null
    dc run --rm --no-deps -T identity </dev/null
    db_grants
}
start_app() {
    dc up -d --no-build --pull never --no-deps web worker proxy
}
health() {
    local url opts=()
    if [[ $DV_PROJECT == dv-test-* ]]; then
        url=https://localhost:18443
        opts=(--cacert "${DV_CA:?}")
    else
        local host
        host=$(dc config --format json | jq -er '.services.web.environment.AllowedHosts')
        [[ $host =~ ^[a-zA-Z0-9.-]+$ ]] || return 1
        url=https://$host
        opts=(--resolve "$host:443:127.0.0.1")
    fi
    local route status
    for route in health/live health/ready account/login; do
        status=$(curl --noproxy '*' -fsS --max-time 8 --retry 20 --retry-delay 3 --retry-all-errors \
            "${opts[@]}" "$url/$route" -o /dev/null -w '%{http_code}') || return 1
        [[ $status == 200 ]] || return 1
    done
}
