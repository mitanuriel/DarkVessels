#!/usr/bin/env bash
# The private service posts its verdict on this exact SHA, run and attempt.
set -euo pipefail
context="darkvessels/hetzner/$GITHUB_RUN_ID/$GITHUB_RUN_ATTEMPT"
for attempt in {1..60}; do
    result=$(gh api "repos/$GITHUB_REPOSITORY/commits/$GITHUB_SHA/statuses?per_page=100" |
        jq -er --arg ctx "$context" --arg owner "${GITHUB_REPOSITORY%/*}" '
        [.[] | select(.context == $ctx and .creator.login == $owner)][0].state // "waiting"')
    case "$result" in
        success) echo "Private deployment confirmed for $GITHUB_SHA"; exit 0 ;;
        pending|waiting) sleep 15 ;;
        *) echo "Private deployment did not pass. Check the operator log." >&2; exit 1 ;;
    esac
done
echo 'No verified deployment within 15 minutes. Check the private service and VM before retrying CI.' >&2
exit 1
