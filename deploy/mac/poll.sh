#!/usr/bin/env bash
# Run only a locally reviewed copy. GitHub supplies data, never executable code.
set -euo pipefail
umask 077
cd "$(dirname "$0")"
export GITHUB_REPOSITORY=mitanuriel/DarkVessels GITHUB_REF=refs/heads/main
api="repos/$GITHUB_REPOSITORY"
export GH_HOST=github.com GH_PROMPT_DISABLED=1
unset GH_TOKEN GITHUB_TOKEN
active_step() {
    local max_age=$1
    gh api "$api/actions/runs/$GITHUB_RUN_ID/attempts/$GITHUB_RUN_ATTEMPT/jobs?per_page=100" |
        jq -e --argjson limit "$max_age" '
          any(.jobs[]; .name=="Publish verified images" and .conclusion=="success") and
          any(.jobs[]; .name=="Deploy to private Hetzner VM" and .status=="in_progress" and
            any(.steps[]; .name=="Wait for verified private deployment" and .status=="in_progress" and
            (now - (.started_at|fromdateiso8601) < $limit)))' >/dev/null
}
if [[ ${1:-} == recheck ]]; then
    active_step 600
    exec bash check-release.sh main
fi

run=$(gh api "$api/actions/workflows/cd.yml/runs?branch=main&event=workflow_run&status=in_progress&per_page=10" |
    jq -r --arg repo "$GITHUB_REPOSITORY" '
    [.workflow_runs[] | select(.head_repository.full_name==$repo and .head_branch=="main" and
      .status=="in_progress" and .event=="workflow_run" and .path==".github/workflows/cd.yml") |
      select(.display_title|test("^Deploy after CI [0-9]+ attempt [0-9]+$")) |
      [.id,.run_attempt,.head_sha,(.display_title|split(" ")|.[3],.[5])] | @tsv] |
    if length==1 then .[0] else empty end')
[[ -n "$run" ]] || exit 0
read -r GITHUB_RUN_ID GITHUB_RUN_ATTEMPT GITHUB_SHA ci attempt <<<"$run"
for num in "$GITHUB_RUN_ID" "$GITHUB_RUN_ATTEMPT" "$ci" "$attempt"; do [[ $num =~ ^[0-9]+$ ]] || exit 1; done
[[ $GITHUB_SHA =~ ^[0-9a-f]{40}$ ]] || exit 1
export GITHUB_RUN_ID GITHUB_RUN_ATTEMPT GITHUB_SHA
root="$HOME/.darkvessels-prod"
DV_RUN_DIR="$root/release-$GITHUB_RUN_ID-$GITHUB_RUN_ATTEMPT"
[[ -d $root && ! -e $DV_RUN_DIR ]] || exit 0
active_step 300 || exit 0
gh api "$api" | jq -e '.private==true' >/dev/null
gh api "$api/actions/runs/$ci/attempts/$attempt" |
    jq -e --arg repo "$GITHUB_REPOSITORY" --arg sha "$GITHUB_SHA" '
    .head_repository.full_name==$repo and .head_branch=="main" and .head_sha==$sha and
    .path==".github/workflows/ci.yml" and .conclusion=="success" and
    (.event=="push" or .event=="workflow_dispatch")' >/dev/null
bash check-release.sh main
# An interrupted or uncertain attempt must never automatically run twice.
mkdir "$DV_RUN_DIR"
context="darkvessels/hetzner/$GITHUB_RUN_ID/$GITHUB_RUN_ATTEMPT"
report() {
    local status=$1 description=$2
    gh api "$api/statuses/$GITHUB_SHA" -f context="$context" -f state="$status" -f description="$description" \
      -f target_url="https://github.com/$GITHUB_REPOSITORY/actions/runs/$GITHUB_RUN_ID" --silent
}
failed() {
    echo "Deployment unconfirmed for $GITHUB_SHA. Inspect the VM before retrying." >&2
    report failure 'Private deployment unconfirmed. Inspect the VM before retrying.' || true
}
trap failed EXIT
report pending 'Checking the release and preparing a verified backup'
artifact=$(gh api "$api/actions/runs/$GITHUB_RUN_ID/artifacts?per_page=100" |
    jq -er --arg name "${DV_RUN_DIR##*/}" '
    [.artifacts[] | select(.name==$name and .expired==false and .size_in_bytes<65536)] |
    select(length==1) | .[0] | [.id,.digest] | @tsv')
read -r id digest <<<"$artifact"
[[ $id =~ ^[0-9]+$ && $digest =~ ^sha256:[0-9a-f]{64}$ ]] || exit 1
gh api "$api/actions/artifacts/$id/zip" >"$DV_RUN_DIR/data.zip"
[[ "sha256:$(shasum -a 256 "$DV_RUN_DIR/data.zip" | cut -d' ' -f1)" == "$digest" ]] || exit 1
unzip -p "$DV_RUN_DIR/data.zip" images.env | head -c 1025 >"$DV_RUN_DIR/images.env"
[[ $(wc -c <"$DV_RUN_DIR/images.env") -le 1024 ]] || exit 1
bash check-release.sh manifest "$GITHUB_SHA" "$DV_RUN_DIR/images.env"
export DV_RUN_DIR
bash upgrade.sh
trap - EXIT
report success 'Hetzner verified the release, running images and service health'
echo "Deployed $GITHUB_SHA"
