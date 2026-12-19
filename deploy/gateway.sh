#!/usr/bin/env bash
# Install this outside the checkout. The key determines the allowed operation.
set -euo pipefail
umask 077
state=$HOME/dv
export DV_PROJECT=darkvessels-production DV_CONFIG="$state/production.env"
exec 9>"$state/lock"
flock -n 9 || { echo "Another operation is in progress." >&2; exit 1; }
scratch=$(mktemp -d "$state/.work.XXXXXXXX")
trap 'rm -rf "$scratch"' EXIT
command=${SSH_ORIGINAL_COMMAND:-}
pending=$state/pending
load_release() {
    cd "$1"
    export DV_IMAGES="$PWD/images.env"
    source deploy/stack.sh
}
fingerprint() {
    # Ignore the random psql restriction tokens added by recent pg_dump versions.
    for db in darkvessels darkvessels_identity; do
        dc exec -T postgis pg_dump -U darkvessels --schema-only "$db" || return 1
    done | sed '/^\\restrict /d; /^\\unrestrict /d' | sha256sum | awk '{print $1}'
}
compatible() {
    local actual
    actual=$(fingerprint)
    [[ -n $actual && $actual == "$(cat "$1/schema")" ]] || {
        echo "Schema changed. Keep writes paused and review isolated recovery." >&2
        exit 1
    }
}
check_receipt() {
    [[ -f $pending && $1 == "$(cat "$pending")" ]] || exit 1
    load_release "$state/current"
    local running
    running=$(dc ps --status running --services)
    if grep -Eq '^(web|worker|proxy|identity|migrator)$' <<<"$running"; then
        echo "Writes may have resumed. Take a new backup." >&2
        exit 1
    fi
}
backup() {
    [[ ! -e $pending && ! -e $state/failed ]] || exit 1
    load_release "$state/current"
    trap 'dc start web worker proxy >&2; rm -rf "$scratch"' EXIT
    dc stop proxy web worker >&2
    bash deploy/archive.sh "$(cat "$state/recipient")" >"$scratch/data.gpg"
    if [[ $command == prepare ]]; then
        sha256sum "$scratch/data.gpg" | awk '{print $1}' >"$scratch/receipt"
        mv "$scratch/receipt" "$pending"
        trap 'rm -rf "$scratch"' EXIT
    else
        dc start web worker proxy >&2
        health >&2
        trap 'rm -rf "$scratch"' EXIT
    fi
    cat "$scratch/data.gpg"
}
activate() {
    local target=$1
    # Invalidate the receipt before the first possible application write.
    touch "$state/failed"
    rm -f "$pending"
    trap 'dc stop proxy web worker >&2; rm -rf "$scratch"' EXIT
    start_app
    health
    if [[ -L $state/current && $(readlink "$state/current") != "$target" ]]; then
        ln -sfn "$(readlink "$state/current")" "$state/previous"
    fi
    ln -sfn "$target" "$state/current"
    trap 'rm -rf "$scratch"' EXIT
    rm -f "$state/failed"
    echo "Healthy release $(head -1 "$DV_IMAGES")"
}
deploy() {
    local sha=$1 receipt=$2 release volumes containers
    cat >"$scratch/images.env"
    git -C "$state/source" fetch origin main
    [[ $(git -C "$state/source" rev-parse FETCH_HEAD) == "$sha" ]] || exit 1
    release=$(mktemp -d "$state/releases/$sha.XXXXXXXX")
    git -C "$state/source" archive "$sha" compose.production.yml deploy | tar -xf - -C "$release"
    mv "$scratch/images.env" "$release/images.env"
    bash "$release/deploy/check-release.sh" manifest "$sha" "$release/images.env"
    if [[ $receipt == INITIAL ]]; then
        [[ ! -L $state/current && ! -e $pending ]] || exit 1
        volumes=$(docker volume ls -q)
        containers=$(docker ps -aq --filter "label=com.docker.compose.project=$DV_PROJECT")
        [[ -z $containers ]] || exit 1
        if grep -q "^${DV_PROJECT}_" <<<"$volumes"; then exit 1; fi
    else
        check_receipt "$receipt"
        compatible "$state/current"
    fi
    load_release "$release"
    dc config --quiet
    dc pull
    db_start
    migrate
    fingerprint >"$release/schema"
    activate "$release"
}
recover() {
    local target
    target=$(readlink "$state/current")
    if [[ $command == resume ]]; then
        [[ -f $pending || -f $state/failed ]] || exit 1
        load_release "$target"
    else
        check_receipt "$1"
        target=$(readlink "$state/previous")
        [[ $(grep '^DV_POSTGIS_IMAGE=' "$target/images.env") == "$(grep '^DV_POSTGIS_IMAGE=' "$DV_IMAGES")" ]] || exit 1
    fi
    compatible "$target"
    load_release "$target"
    activate "$target"
}
if [[ $1 == release && $command =~ ^deploy\ ([0-9a-f]{40})\ (INITIAL|[a-f0-9]{64})$ ]]; then
    deploy "${BASH_REMATCH[1]}" "${BASH_REMATCH[2]}"
elif [[ $1 == backup && $command =~ ^(prepare|backup)$ ]]; then
    backup
elif [[ $1 == backup && $command == resume ]]; then
    recover
elif [[ $1 == backup && $command =~ ^rollback\ ([0-9a-f]{64})$ ]]; then
    recover "${BASH_REMATCH[1]}"
else
    echo "Unsupported operation." >&2
    exit 2
fi
