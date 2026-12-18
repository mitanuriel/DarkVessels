#!/usr/bin/env bash
# Run only on a fresh hosted runner, from the repository root.
set -euo pipefail
[[ "${GITHUB_ACTIONS:-}" == true && "${RUNNER_ENVIRONMENT:-}" == github-hosted ]]
[[ "$GITHUB_RUN_ID" =~ ^[0-9]+$ && "$GITHUB_RUN_ATTEMPT" =~ ^[0-9]+$ ]]
project="dv-passive-$GITHUB_RUN_ID-$GITHUB_RUN_ATTEMPT"
private="${RUNNER_TEMP:?}/$project"
base="$PWD/scripts/dynamic-analysis"
compose=(docker compose --env-file .env.example -p "$project" -f compose.yml -f "$base/compose.yml" --profile maintenance)
helper=(python3 -B "$base/fixture.py")
stage=initialization
exec 3>&1
# Never relay container, HTTP or tool output to Actions.
exec >/dev/null 2>&1
trap 'echo "Failed stage: $stage" >&3' ERR

if [[ "${1:-}" == cleanup ]]; then
    stage=cleanup
    failed=0
    if docker container inspect "$project" >/dev/null; then
        docker rm -f "$project" || failed=1
    fi
    "${compose[@]}" down -v --remove-orphans || failed=1
    rm -rf -- "$private" || failed=1
    for kind in container network volume; do
        remaining=$(docker "$kind" ls -q --filter "label=com.docker.compose.project=$project") || failed=1
        if [[ -n "$remaining" ]]; then failed=1; fi
    done
    [[ "$failed" == 0 && ! -e "$private" ]]
    echo "Disposable resources removed" >&3
    exit 0
fi

stage=configuration
mkdir -m 700 "$private"
"${compose[@]}" config --format json | "${helper[@]}" validate
image=$("${helper[@]}" image)
stage=build
docker pull "$image"
"${compose[@]}" build postgis web worker migrator
stage=database
"${compose[@]}" up -d --wait --wait-timeout 120 postgis
"${compose[@]}" run --rm migrator
stage=startup
"${compose[@]}" up -d --no-build web worker
for service in postgis web worker; do
    [[ -n "$("${compose[@]}" ps --status running -q "$service")" ]]
done
for network in data egress; do
    [[ "$(docker network inspect -f '{{.Internal}}' "${project}_$network")" == true ]]
done
stage=readiness-and-capture
# All networks are internal. Use only loopback within Web's network namespace.
web=$("${compose[@]}" ps -q web)
docker run --rm --name "$project" --network "container:$web" \
    --user "$(id -u):$(id -g)" --read-only --cap-drop ALL --security-opt no-new-privileges \
    --log-driver none -v "$base/fixture.py:/fixture.py:ro" -v "$private:/capture:rw" \
    --entrypoint python3 "$image" -B /fixture.py capture /capture

for sample in control fixture; do
    stage="passive-$sample"
    mkdir "$private/$sample"
    # The image's non-root zap user needs write access only to this empty directory.
    chmod 777 "$private/$sample"
    chmod 644 "$private/$sample.har"
    timeout --kill-after=10s 300s docker run --rm --name "$project" \
        --network none --user zap --cap-drop ALL --security-opt no-new-privileges \
        --log-driver none --memory 2g --cpus 2 \
        -v "$private/$sample.har:/input/messages.har:ro" \
        -v "$base/plan.yaml:/input/plan.yaml:ro" \
        -v "$private/$sample:/output:rw" \
        "$image" zap.sh -cmd -silent -autorun /input/plan.yaml
    stage="report-file-$sample"
    [[ -f "$private/$sample/result.json" && ! -L "$private/$sample/result.json" ]]
    mv "$private/$sample/result.json" "$private/$sample.json"
done
stage=summary
"${helper[@]}" publish "$private" "$RUNNER_TEMP/passive-summary.json" >&3
