#!/usr/bin/env bash
# Called with application writes paused. Only ciphertext goes to stdout.
set -euo pipefail
source deploy/stack.sh
[[ $# == 1 && $1 =~ ^[0-9A-Fa-f]{40}$ && ! -t 1 ]] || exit 2
gpg --batch --list-keys "$1" >/dev/null
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
running=$(dc ps --status running --services)
if grep -Eq '^(web|worker|migrator|identity)$' <<<"$running"; then
    echo "Pause application writes before archiving." >&2
    exit 1
fi
for db in darkvessels darkvessels_identity; do
    dc exec -T postgis pg_dump -U darkvessels --format=custom "$db" >"$work/$db.dump"
    test -s "$work/$db.dump"
done
web=$(dc ps -aq web)
[[ -n $web ]]
pg=$(docker inspect "$(dc ps -q postgis)" --format '{{.Image}}')
docker run --rm --network none --user 0:0 --volumes-from "$web:ro" --entrypoint tar "$pg" \
    -C /home/app/.aspnet/DataProtection-Keys -cf - . >"$work/keys.tar"
tar -tf "$work/keys.tar" | grep -E '^\./key-[a-f0-9-]+\.xml$' >/dev/null
# The manifest contains image references only. Database passwords stay on the host.
cp "$DV_IMAGES" "$work/images.env"
tar -C "$work" -cf - darkvessels.dump darkvessels_identity.dump keys.tar images.env |
    gpg --batch --trust-model always --recipient "$1" --encrypt --output -
