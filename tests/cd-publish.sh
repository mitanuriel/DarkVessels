#!/usr/bin/env bash
# Trigger each publication failure without Docker, registry access or a token.
set -euo pipefail
cd "$(dirname "$0")/.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
export GITHUB_REPOSITORY=mitanuriel/DarkVessels GITHUB_RUN_ID=123 GITHUB_RUN_ATTEMPT=2
export GITHUB_SHA=1111111111111111111111111111111111111111
export PATH="$work:$PATH"
cat > "$work/docker" <<'DOCKER'
#!/usr/bin/env bash
set -eu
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
for scenario in ok classic; do
    SCENARIO="$scenario" bash deploy/publish.sh > "$work/images"
    bash deploy/check-release.sh manifest "$GITHUB_SHA" "$work/images"
done
for scenario in denied duplicate wrong public invisible; do
    if SCENARIO="$scenario" bash deploy/publish.sh >"$work/rejected" 2>/dev/null; then
        echo "Publication unexpectedly succeeded for $scenario" >&2
        exit 1
    fi
    if bash deploy/check-release.sh manifest "$GITHUB_SHA" "$work/rejected"; then exit 1; fi
done
echo 'Offline CD publication checks passed'
