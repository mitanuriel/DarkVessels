#!/usr/bin/env bash
# Offline rejection tests: no Docker engine, repository credentials or network.
set -euo pipefail
cd "$(dirname "$0")/.."
temp=$(mktemp -d)
trap 'rm -rf "$temp"' EXIT
sha=$(printf '%040d' 1)
digest=$(printf '%064d' 2)
reject() {
    if "$@" >/dev/null 2>&1; then
        echo "Expected failure: $1 $2" >&2
        exit 1
    fi
}
{
    echo "DV_REVISION=$sha"
    for name in web worker migrator postgis; do
        key=$(echo "$name" | tr '[:lower:]' '[:upper:]')
        echo "DV_${key}_IMAGE=ghcr.io/mitanuriel/darkvessels-$name@sha256:$digest"
    done
} >"$temp/valid"
bash deploy/check-release.sh manifest "$sha" "$temp/valid"
reject bash deploy/check-release.sh manifest "$(printf '%040d' 3)" "$temp/valid"
for filter in '2d' 's/@sha256:.*/:latest/' 's/mitanuriel/other/' 's/vessels-worker/vessels-web/'; do
    sed "$filter" "$temp/valid" >"$temp/bad"
    reject bash deploy/check-release.sh manifest "$sha" "$temp/bad"
done
cp "$temp/valid" "$temp/bad"
echo 'DV_HOST=unexpected.invalid' >>"$temp/bad"
reject bash deploy/check-release.sh manifest "$sha" "$temp/bad"
for job in Verify Containerize Hadolint Analyze "Passive fixture checks"; do
    jq -nc --arg name "$job" '{name:$name,app:{slug:"github-actions"},conclusion:"success",status:"completed"}'
done >"$temp/jobs"
echo '{"name":"SonarCloud Code Analysis","app":{"slug":"sonarqubecloud"},"conclusion":"success","status":"completed"}' >>"$temp/jobs"
jq -s '{check_runs:.}' "$temp/jobs" >"$temp/good"
bash deploy/check-release.sh checks <"$temp/good"
for filter in '.check_runs[0].conclusion="failure"' '.check_runs[1].status="queued"' 'del(.check_runs[5])' '.check_runs[5].app.slug="unknown"'; do
    jq "$filter" "$temp/good" >"$temp/bad"
    reject bash deploy/check-release.sh checks <"$temp/bad"
done
# Exercise the real main gate without network or credentials.
mkdir "$temp/bin"
cat >"$temp/bin/gh" <<'STUB'
#!/usr/bin/env bash
set -eu
case "$2" in
    "repos/mitanuriel/DarkVessels/commits/main") echo "$MAIN_TIP" ;;
    "repos/mitanuriel/DarkVessels/commits/$GITHUB_SHA/check-runs?per_page=100") cat "$TEST_CHECKS" ;;
    *) exit 2 ;;
esac
STUB
chmod +x "$temp/bin/gh"
(
    export PATH="$temp/bin:$PATH" GITHUB_REPOSITORY=mitanuriel/DarkVessels
    export GITHUB_REF=refs/heads/main GITHUB_SHA="$sha" MAIN_TIP="$sha" TEST_CHECKS="$temp/good"
    bash deploy/check-release.sh main
    reject env GITHUB_REPOSITORY=other/DarkVessels bash deploy/check-release.sh main
    reject env GITHUB_SHA=bad MAIN_TIP=bad bash deploy/check-release.sh main
    reject env GITHUB_REF=refs/heads/develop bash deploy/check-release.sh main
    reject env MAIN_TIP="$(printf '%040d' 3)" bash deploy/check-release.sh main
    reject env TEST_CHECKS="$temp/bad" bash deploy/check-release.sh main
)
for file in deploy/mac/*.sh; do bash -n "$file"; done
ruby tests/cd-contract.rb
bash tests/private-cd.sh "$temp"
bash tests/mac-upgrade.sh "$temp"
bash tests/cd-publish.sh
bash deploy/check-release.sh inputs "$sha" "$sha" false ""
bash deploy/check-release.sh inputs "$sha" "$sha" true INITIAL
bash deploy/check-release.sh inputs "$sha" "$sha" true "$digest"
reject bash deploy/check-release.sh inputs "$sha" "$sha" true ""
reject bash deploy/check-release.sh inputs "$sha" "$sha" false INITIAL
reject bash deploy/check-release.sh inputs "$sha" "$sha" true "$sha"
reject bash deploy/check-release.sh inputs "$sha" "$sha" yes INITIAL
reject bash deploy/check-release.sh inputs "$sha" "$(printf '%040d' 3)" false ""
reject bash deploy/check-release.sh inputs bad bad true INITIAL
echo 'Release contract passed'
