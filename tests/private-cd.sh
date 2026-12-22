#!/usr/bin/env bash
# No network, Keychain, Docker or real credentials. Stub the GitHub and Mac boundaries.
set -euo pipefail
cd "$(dirname "$0")/.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
export HOME="$work" PATH="$work/bin:$PATH" SHA="$(printf '%040d' 1)"
mkdir -p "$work/bin" "$work/service" "$work/.darkvessels-prod"
cp deploy/check-release.sh deploy/wait-hetzner.sh deploy/mac/poll.sh "$work/service/"
cat >"$work/service/upgrade.sh" <<'STUB'
#!/usr/bin/env bash
set -eu
echo "upgrade" >> "$HOME/trace"
test "$MODE" != backup-failed
bash "$PWD/poll.sh" recheck
echo "activated" >> "$HOME/trace"
STUB
cat >"$work/bin/gh" <<'STUB'
#!/usr/bin/env bash
set -eu
entry="repos/mitanuriel/DarkVessels"
case "$2" in
    "$entry") echo '{"private":true}' ;;
    "$entry"/actions/workflows/cd.yml/runs*)
        echo '{"workflow_runs":[{"id":321,"run_attempt":1,"head_sha":"'$SHA'","display_title":"Deploy after CI 123 attempt 1","event":"workflow_run","path":".github/workflows/cd.yml","head_branch":"main","head_repository":{"full_name":"mitanuriel/DarkVessels"},"status":"in_progress"}]}' ;;
    "$entry"/actions/runs/123/attempts/1)
        event=push
        if [[ "$MODE" == pr ]]; then event=pull_request; fi
        echo '{"head_sha":"'$SHA'","head_repository":{"full_name":"mitanuriel/DarkVessels"},"conclusion":"success","head_branch":"main","path":".github/workflows/ci.yml","event":"'$event'"}' ;;
    "$entry"/actions/runs/321/attempts/1/jobs*)
        step=in_progress
        if [[ "$MODE" == cancelled ]]; then step=cancelled; fi
        echo '{"jobs":[{"name":"Publish verified images","conclusion":"success"},{"name":"Deploy to private Hetzner VM","status":"in_progress","steps":[{"name":"Wait for verified private deployment","status":"'$step'","started_at":"'$(date -u +%FT%TZ)'"}]}]}' ;;
    "$entry"/commits/main)
        if [[ "$MODE" == stale || ( "$MODE" == moved && -f "$HOME/trace" ) ]]; then echo "other"; else echo "$SHA"; fi ;;
    "$entry"/commits/*/check-runs*)cat "$HOME/good" ;;
    "$entry"/actions/runs/321/artifacts*)
        digest=$(shasum -a 256 "$HOME/data.zip" | cut -d' ' -f1)
        if [[ "$MODE" == corrupt ]]; then digest=$(printf '%064d' 7); fi
        echo '{"artifacts":[{"id":12,"expired":false,"size_in_bytes":400,"name":"release-321-1","digest":"sha256:'$digest'"}]}' ;;
    "$entry"/actions/artifacts/12/zip) cat "$HOME/data.zip" ;;
    "$entry"/statuses/*) echo "$*" >>"$HOME/reports" ;;
    "$entry"/commits/*/statuses*)
        ctx=darkvessels/hetzner/321/1
        owner=mitanuriel
        state=success
        case "$MODE" in
            wrong-owner) owner=untrusted ;;
            wrong-run) ctx=other ;;
            timeout) echo '[]'; exit 0 ;;
            failed) state=failure ;;
        esac
        echo '[{"context":"'$ctx'","creator":{"login":"'$owner'"},"state":"'$state'"}]' ;;
    *) echo "Unexpected API request: $2" >&2; exit 1 ;;
esac
STUB
printf '#!/bin/sh\nexit 0\n' >"$work/bin/sleep"
chmod +x "$work/bin/"*
cp "$1/good" "$work/good"
cp "$1/valid" "$work/images.env"
(cd "$work"; zip -q data.zip images.env)
cd "$work/service"
export GITHUB_REPOSITORY=mitanuriel/DarkVessels GITHUB_SHA="$SHA" GITHUB_RUN_ID=321 GITHUB_RUN_ATTEMPT=1 MODE=ok
bash wait-hetzner.sh
for MODE in failed wrong-owner wrong-run timeout; do
    if bash wait-hetzner.sh >/dev/null 2>&1; then echo "Accepted $MODE"; exit 1; fi
done
for MODE in pr cancelled stale corrupt backup-failed moved ok; do
    export HOME="$work/$MODE"
    mkdir -p "$HOME/.darkvessels-prod"
    cp "$work/good" "$work/data.zip" "$HOME"
    bash poll.sh >/dev/null 2>&1 || true
    if [[ $MODE == ok ]]; then
        grep -q '^activated$' "$HOME/trace"
        grep -q 'state=success' "$HOME/reports"
        bash poll.sh >/dev/null 2>&1 || true
        [[ $(grep -c '^activated$' "$HOME/trace") == 1 ]] || exit 1
    else
        if grep -q '^activated$' "$HOME/trace" 2>/dev/null; then echo "Activated $MODE"; exit 1; fi
        if [[ $MODE == moved || $MODE == backup-failed ]]; then
            grep -q 'state=failure' "$HOME/reports"
        else
            [[ ! -e "$HOME/trace" ]] || exit 1
        fi
    fi
done
echo 'Private deployment contracts passed'
