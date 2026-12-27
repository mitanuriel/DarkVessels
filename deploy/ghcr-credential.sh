#!/usr/bin/env bash
# Docker credential helper for the private publication job. Only Docker reads stdout.
set -euo pipefail
[[ $# == 1 && $1 == get && -n ${GITHUB_ACTOR:-} && -n ${GH_TOKEN:-} ]] || exit 1
# Read the entire request, including requests without a terminating newline.
exec jq -Rsec '
    select(. == "ghcr.io" or . == "ghcr.io\n")
    | {Username: env.GITHUB_ACTOR, Secret: env.GH_TOKEN}
'
