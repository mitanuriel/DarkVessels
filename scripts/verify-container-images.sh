#!/usr/bin/env bash
set -euo pipefail

web_image="${1:-darkvessels/web:local}"
worker_image="${2:-darkvessels/worker:local}"
migrator_image="${3:-darkvessels/migrator:local}"
postgis_image="${4:-darkvessels/postgis:local}"

verify_image() {
  local image="$1"
  local maximum_mib="$2"
  local size_bytes
  local configured_user
  local sdk_list

  size_bytes="$(docker image inspect "$image" --format '{{.Size}}')"
  configured_user="$(docker image inspect "$image" --format '{{.Config.User}}')"
  sdk_list="$(docker run --rm --entrypoint dotnet "$image" --list-sdks)"

  if (( size_bytes > maximum_mib * 1024 * 1024 )); then
    echo "$image exceeds the ${maximum_mib} MiB image-size budget." >&2
    exit 1
  fi

  if [[ -z "$configured_user" || "$configured_user" == "0" || "$configured_user" == "root" ]]; then
    echo "$image is not configured to run as a non-root user." >&2
    exit 1
  fi

  if [[ -n "$sdk_list" ]]; then
    echo "$image contains a .NET SDK and is not a runtime-only image." >&2
    exit 1
  fi

  printf '%s: %s MiB, user %s, runtime-only\n' \
    "$image" "$((size_bytes / 1024 / 1024))" "$configured_user"
}

verify_non_root_image() {
  local image="$1"
  local configured_user

  configured_user="$(docker image inspect "$image" --format '{{.Config.User}}')"

  if [[ -z "$configured_user" || "$configured_user" == "0" || "$configured_user" == "root" ]]; then
    echo "$image is not configured to run as a non-root user." >&2
    exit 1
  fi

  printf '%s: user %s\n' "$image" "$configured_user"
}

verify_image "$web_image" 150
verify_image "$worker_image" 110
verify_image "$migrator_image" 110
verify_non_root_image "$postgis_image"
