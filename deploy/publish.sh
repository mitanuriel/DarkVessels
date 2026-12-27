#!/usr/bin/env bash
# Write only the verified manifest to stdout. Never grant this process SSH credentials.
set -euo pipefail
[[ $GITHUB_REPOSITORY == mitanuriel/DarkVessels && $GITHUB_SHA =~ ^[a-f0-9]{40}$ ]]
[[ $GITHUB_RUN_ID =~ ^[0-9]+$ && $GITHUB_RUN_ATTEMPT =~ ^[0-9]+$ ]]
[[ -n ${GITHUB_ACTOR:-} && -n ${GH_TOKEN:-} ]] || { echo "Missing registry job identity" >&2; exit 1; }

# Give push and Buildx the same registry-specific helper. No credentials in config.json.
docker_dir=$(mktemp -d "${RUNNER_TEMP:?}/dv-ghcr.XXXXXXXXXX")
trap 'rm -rf -- "$docker_dir"' EXIT
install -m 700 deploy/ghcr-credential.sh "$docker_dir/docker-credential-dv-ghcr"
printf '%s\n' '{"credHelpers":{"ghcr.io":"dv-ghcr"}}' > "$docker_dir/config.json"
export DOCKER_CONFIG="$docker_dir" PATH="$docker_dir:$PATH"

echo "DV_REVISION=$GITHUB_SHA"
for app in web worker migrator postgis; do
    package="darkvessels-$app"
    repo="ghcr.io/mitanuriel/$package"
    tag="$repo:$GITHUB_SHA-$GITHUB_RUN_ID-$GITHUB_RUN_ATTEMPT"
    image="dv/$app:candidate"
    # Docker 29 can report an OCI index ID for a tested image. Read the selected
    # platform's config digest from the save manifest on both supported stores.
    config=$(docker image save --platform linux/amd64 "$image" | tar -xOf - manifest.json |
        jq -er 'if length == 1 then .[0].Config else error("Expected one AMD64 image") end')
    case "$config" in
        blobs/sha256/*) local_id="sha256:${config#blobs/sha256/}" ;;
        *.json) local_id="sha256:${config%.json}" ;;
        *) echo "Unexpected image config path for $image" >&2; exit 1 ;;
    esac
    [[ $local_id =~ ^sha256:[0-9a-f]{64}$ ]]
    docker tag "$image" "$tag"
    # The host runs only AMD64. Avoid uploading an index with extra untagged manifests.
    if ! result=$(docker push --platform linux/amd64 "$tag"); then
        echo "Push failed for $repo. Check package Actions access, package creation and billing limits." >&2
        exit 1
    fi
    digest=$(awk '$2=="digest:" {print $3}' <<<"$result")
    [[ $digest =~ ^sha256:[a-f0-9]{64}$ ]] || { echo "Missing or ambiguous digest for $repo." >&2; exit 1; }
    gh api "users/mitanuriel/packages/container/$package" --jq .visibility | grep -Fxq private || {
        echo "Cannot confirm private visibility for $repo." >&2
        exit 1
    }
    # The remote manifest must refer to the config of the exact image tested locally.
    docker buildx imagetools inspect "$repo@$digest" --raw |
        jq -e --arg id "$local_id" '.config.digest == $id' >/dev/null
    key=$(echo "$app" | tr '[:lower:]' '[:upper:]')
    echo "DV_${key}_IMAGE=$repo@$digest"
done
