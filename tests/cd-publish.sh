#!/usr/bin/env bash
# Trigger each publication failure with offline stubs and synthetic credentials.
set -euo pipefail
cd "$(dirname "$0")/.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
export GITHUB_REPOSITORY=mitanuriel/DarkVessels GITHUB_RUN_ID=123 GITHUB_RUN_ATTEMPT=2
export GITHUB_SHA=1111111111111111111111111111111111111111
export PATH="$work:$PATH"
export GITHUB_ACTOR=fixture-actor GH_TOKEN=synthetic-fixture-token
export DOCKER_CONFIG="$work/original" RUNNER_TEMP="$work/tmp"
mkdir "$DOCKER_CONFIG" "$RUNNER_TEMP"
echo '{}' > "$DOCKER_CONFIG/config.json"
cat > "$work/docker" <<'DOCKER'
#!/usr/bin/env bash
set -euo pipefail
if [[ $1 == push || $1 == buildx ]]; then
    [[ $DOCKER_CONFIG == "$RUNNER_TEMP/"* ]] || { echo "Expected isolated Docker configuration" >&2; exit 1; }
    jq -e '. == {"credHelpers":{"ghcr.io":"dv-ghcr"}}' "$DOCKER_CONFIG/config.json" >/dev/null
    printf %s ghcr.io | docker-credential-dv-ghcr get |
        jq -e '. == {Username:"fixture-actor",Secret:"synthetic-fixture-token"}' >/dev/null
fi
case "$1" in
    image)
        if [[ $2 == inspect ]]; then
            # Docker 29 with containerd reports the index, not the config.
            printf 'sha256:%064d\n' 99
        else
            [[ $2 == save && $3 == --platform && $4 == linux/amd64 ]]
            cd "$(dirname "$0")"
            if [[ $SCENARIO == classic ]]; then
                printf '[{"Config":"%064d.json"}]' 1 > manifest.json
            else
                printf '[{"Config":"blobs/sha256/%064d"}]' 1 > manifest.json
            fi
            tar -cf - manifest.json
        fi
        ;;
    tag) app=${2#dv/}; [[ $3 == "ghcr.io/mitanuriel/darkvessels-${app%:candidate}:$GITHUB_SHA-123-2" ]] ;;
    push)
        [[ $2 == --platform && $3 == linux/amd64 ]]
        [[ $SCENARIO != denied ]] || exit 1
        printf 'tag: digest: sha256:%064d size: 40\n' 2
        if [[ $SCENARIO == duplicate ]]; then printf 'tag: digest: sha256:%064d size: 44\n' 3; fi
        ;;
    buildx)
        [[ $2 == imagetools && $3 == inspect && $4 == *@sha256:* && $5 == --raw ]]
        id=1
        if [[ $SCENARIO == wrong ]]; then id=2; fi
        printf '{"config":{"digest":"sha256:%064d"}}\n' "$id"
        ;;
    *) exit 2 ;;
esac
DOCKER
cat > "$work/gh" <<'GH'
#!/usr/bin/env bash
set -eu
[[ $1 == api && $2 == users/mitanuriel/packages/container/darkvessels-* && $4 == .visibility ]]
if [[ $SCENARIO == invisible ]]; then exit 1; fi
if [[ $SCENARIO == public ]]; then echo public; else echo private; fi
GH
chmod +x "$work/gh" "$work/docker"
check_cleanup() {
    [[ $(cat "$DOCKER_CONFIG/config.json") == '{}' ]]
    [[ -z $(ls -A "$RUNNER_TEMP") ]]
    if grep -Fq "$GH_TOKEN" "$work/images" "$work/log"; then
        echo 'Registry credential escaped into release output' >&2
        exit 1
    fi
}
for scenario in ok classic; do
    SCENARIO="$scenario" bash deploy/publish.sh > "$work/images" 2>"$work/log"
    check_cleanup
    bash deploy/check-release.sh manifest "$GITHUB_SHA" "$work/images"
done
for scenario in denied duplicate wrong public invisible; do
    if SCENARIO="$scenario" bash deploy/publish.sh >"$work/images" 2>"$work/log"; then
        echo "Publication unexpectedly succeeded for $scenario" >&2
        exit 1
    fi
    check_cleanup
    if bash deploy/check-release.sh manifest "$GITHUB_SHA" "$work/images"; then exit 1; fi
done
for missing in GITHUB_ACTOR GH_TOKEN; do
    if env -u "$missing" SCENARIO=ok bash deploy/publish.sh >"$work/images" 2>"$work/log"; then
        echo "Publication unexpectedly succeeded without $missing" >&2
        exit 1
    fi
    [[ ! -s $work/images ]]
    check_cleanup
done
# Docker's get protocol accepts an exact host with or without a final newline.
printf 'ghcr.io\n' | bash deploy/ghcr-credential.sh get |
    jq -e '. == {Username:"fixture-actor",Secret:"synthetic-fixture-token"}' >/dev/null
reject_helper() {
    if printf %s "$1" | bash deploy/ghcr-credential.sh "$2" >"$work/out" 2>"$work/err"; then
        echo 'Unexpected credential helper success' >&2
        exit 1
    fi
    [[ ! -s $work/out && ! -s $work/err ]]
}
for registry in '' 'ghcr.io.invalid' 'other.invalid' 'ghcr.io:443' $'ghcr.io\nother.invalid'; do
    reject_helper "$registry" get
done
for op in store erase list; do reject_helper ghcr.io "$op"; done
GH_TOKEN='' reject_helper ghcr.io get
GITHUB_ACTOR='' reject_helper ghcr.io get
echo 'Offline CD publication checks passed'
