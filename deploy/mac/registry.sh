#!/usr/bin/env bash
# Executed over the operator's pinned SSH connection as dvdeploy.
# Only this locally reviewed file and validated digest references cross the boundary.
set -euo pipefail
umask 077
cd "$HOME/dv"
[[ $# == 5 && $1 =~ ^[0-9a-f]{40}$ && -L current && ! -e pending && ! -e failed ]] || exit 1
sha=$1
shift
[[ "$(stat -f -c %T /dev/shm)" == tmpfs ]] || exit 1
[[ ! -e "$HOME/.docker/config.json" && ! -L "$HOME/.docker/config.json" ]] || exit 1
export DOCKER_CONFIG
DOCKER_CONFIG=$(mktemp -d /dev/shm/dv-pull.XXXXXXXX)
cleanup() {
    local config="$HOME/.docker/config.json"
    if [[ -L $config && $(readlink "$config") == "$DOCKER_CONFIG/config.json" ]]; then
        unlink "$config"
    fi
    rm -f "$DOCKER_CONFIG/config.json"
    rmdir "$DOCKER_CONFIG"
}
trap cleanup EXIT
docker login ghcr.io -u mitanuriel --password-stdin >/dev/null 2>&1
for image in "$@"; do
    docker pull --platform linux/amd64 --quiet "$image" >/dev/null
    docker image inspect "$image" | jq -e --arg image "$image" '
      .[0] | .Architecture=="amd64" and .Os=="linux" and
      (.RepoDigests | index($image)!=null)' >/dev/null
done
# Only a rebuild of the same PostgreSQL base and initialization SQL is automatic.
old=$(sed -n 's/^DV_POSTGIS_IMAGE=//p' current/images.env)
docker image inspect "$old" "$4" | jq -e '
  (.[0].RootFS.Layers[:-1]==.[1].RootFS.Layers[:-1]) and
  ((.[0].Config|del(.Labels))==(.[1].Config|del(.Labels)))' >/dev/null
init_hash() {
    local reference=$1
    docker run --rm --network none --read-only --entrypoint sha256sum "$reference" \
      /docker-entrypoint-initdb.d/20-identity-database.sql
}
old_init=$(init_hash "$old")
new_init=$(init_hash "$4")
[[ -n $new_init && $old_init == "$new_init" ]] || exit 1
# The gateway runs in a separate SSH session. Lend it the RAM-only login briefly.
mkdir -p "$HOME/.docker"
ln -sT "$DOCKER_CONFIG/config.json" "$HOME/.docker/config.json"
env -u DOCKER_CONFIG docker manifest inspect "$4" | jq -e '.config.digest|startswith("sha256:")' >/dev/null
previous=$(readlink current)
echo 'Registry ready'
for n in {1..300}; do
    if [[ $(readlink current) != "$previous" ]] && grep -Fxq "DV_REVISION=$sha" current/images.env; then break; fi
    sleep 2
done
cleanup
trap - EXIT
echo 'Registry cleared'
