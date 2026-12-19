#!/usr/bin/env bash
set -euo pipefail
set +x
if [[ $# != 4 || ! -t 0 ]]; then
    echo "Usage: create-account.sh ENV_FILE USER_ID ORGANISATION_ID Buyer|MaritimeAnalyst|PlatformOperator" >&2
    exit 2
fi
read -r -s -p 'New password: ' password
printf '\n'
read -r -s -p 'Repeat password: ' confirmation
printf '\n'
if [[ -z "$password" || "$password" != "$confirmation" ]]; then
    echo 'Passwords are empty or do not match.' >&2
    exit 2
fi
printf '%s\n' "$password" | docker compose --env-file "$1" -f compose.production.yml \
    --profile maintenance run --rm -T identity --create-account "$2" "$3" "$4"
echo 'Account created.'
