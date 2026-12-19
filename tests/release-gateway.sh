#!/usr/bin/env bash
# Simulate a private host using only temporary files and command stubs.
set -euo pipefail
cd "$(dirname "$0")/.."
temp=$(mktemp -d)
trap 'rm -rf "$temp"' EXIT
export HOME=$temp PATH="$temp/bin:$PATH"
mkdir -p "$HOME/dv/source" "$HOME/dv/releases" "$HOME/bin"
export ROOT=$PWD REVISION=$(printf '%040d' 1) RECEIPT=$(printf '%064d' 3)
touch "$HOME/dv/production.env"
cp deploy/gateway.sh "$HOME/dv/gateway.sh"
cat >"$HOME/bin/git" <<'STUB'
#!/usr/bin/env bash
case "$3" in
    fetch) exit 0 ;;
    rev-parse) echo "$REVISION" ;;
    archive) tar -C "$ROOT" -cf - compose.production.yml deploy ;;
    *) exit 2 ;;
esac
STUB
cat >"$HOME/bin/docker" <<'STUB'
#!/usr/bin/env bash
echo "$*" >>"$HOME/calls"
case " $* " in
    *" pull "*) [[ ! -f $HOME/missing ]] ;;
    *" pg_dump "*) cat "$HOME/schema" ;;
    *" config --format json "*) echo '{"services":{"web":{"environment":{"AllowedHosts":"test.invalid"}}}}' ;;
    *" volume ls "*) if [[ -f $HOME/existing ]]; then echo darkvessels-production_postgis-data; fi ;;
    *" run "*" migrator "*) [[ ! -f $HOME/migration-error ]] ;;
esac
STUB
echo '#!/bin/sh' >"$HOME/bin/flock"
printf '#!/bin/sh\nif [ -f "$HOME/unhealthy" ]; then echo 302; else echo 200; fi\n' >"$HOME/bin/curl"
printf '#!/bin/sh\nshasum -a 256 "$@"\n' >"$HOME/bin/sha256sum"
chmod +x "$HOME/bin/"*
echo 'schema-v1' >"$HOME/schema"
{
    echo "DV_REVISION=$REVISION"
    for name in web worker migrator postgis; do
        key=$(echo "$name" | tr '[:lower:]' '[:upper:]')
        echo "DV_${key}_IMAGE=ghcr.io/mitanuriel/darkvessels-$name@sha256:$RECEIPT"
    done
} >"$HOME/manifest"
invoke() {
    SSH_ORIGINAL_COMMAND="$2" bash "$HOME/dv/gateway.sh" "$1" <"$HOME/manifest"
}
reject() {
    if invoke "$@" >/dev/null 2>&1; then echo "Unexpected acceptance of $2"; exit 1; fi
}
reject release "deploy $REVISION INITIAL; id"
reject backup "deploy $REVISION INITIAL"
reject release backup
touch "$HOME/existing"
reject release "deploy $REVISION INITIAL"
rm "$HOME/existing"
touch "$HOME/missing"
reject release "deploy $REVISION INITIAL"
grep -q ' pull' "$HOME/calls"
if grep -Eq ' (up|stop|run) ' "$HOME/calls"; then exit 1; fi
rm "$HOME/missing"
invoke release "deploy $REVISION INITIAL"
first=$(readlink "$HOME/dv/current")
reject release "deploy $REVISION INITIAL"
reject release "deploy $REVISION $RECEIPT"
echo "$RECEIPT" >"$HOME/dv/pending"
touch "$HOME/migration-error"
reject release "deploy $REVISION $RECEIPT"
test "$(readlink "$HOME/dv/current")" = "$first"
echo 'schema-v2' >"$HOME/schema"
reject backup resume
echo 'schema-v1' >"$HOME/schema"
invoke backup resume
test ! -e "$HOME/dv/pending"
rm "$HOME/migration-error"
touch "$HOME/unhealthy"
echo "$RECEIPT" >"$HOME/dv/pending"
reject release "deploy $REVISION $RECEIPT"
test "$(readlink "$HOME/dv/current")" = "$first"
test ! -e "$HOME/dv/pending"
grep -q 'stop proxy web worker' "$HOME/calls"
rm "$HOME/unhealthy"
invoke backup resume
echo "$RECEIPT" >"$HOME/dv/pending"
invoke release "deploy $REVISION $RECEIPT"
test "$(readlink "$HOME/dv/previous")" = "$first"
echo "$RECEIPT" >"$HOME/dv/pending"
echo 'schema-v2' >"$HOME/schema"
reject backup "rollback $RECEIPT"
echo 'schema-v1' >"$HOME/schema"
invoke backup "rollback $RECEIPT"
test "$(readlink "$HOME/dv/current")" = "$first"
reject backup "rollback $RECEIPT"
echo "Release gateway simulation passed"
