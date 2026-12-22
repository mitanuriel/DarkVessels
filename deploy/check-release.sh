#!/usr/bin/env bash
set -euo pipefail
case "${1:-}" in
    inputs)
        [[ $# == 5 && $2 =~ ^[0-9a-f]{40}$ && $2 == "$3" ]] || exit 2
        case "$4" in
            true) [[ $5 =~ ^(INITIAL|[a-f0-9]{64})$ ]] || exit 2 ;;
            false) [[ -z $5 ]] || exit 2 ;;
            *) exit 2 ;;
        esac
        ;;
    manifest)
        [[ $# == 3 && $2 =~ ^[0-9a-f]{40}$ && -f $3 ]] || exit 2
        # Treat the artifact as data. Never source or eval a downloaded file.
        {
            IFS= read -r line && [[ "$line" == "DV_REVISION=$2" ]] || exit 1
            for name in web worker migrator postgis; do
                key=$(echo "$name" | tr '[:lower:]' '[:upper:]')
                IFS= read -r line || exit 1
                prefix="DV_${key}_IMAGE=ghcr.io/mitanuriel/darkvessels-$name@sha256:"
                [[ "$line" == "$prefix"* && ${line#"$prefix"} =~ ^[a-f0-9]{64}$ ]] || exit 1
            done
            if IFS= read -r line || [[ -n $line ]]; then exit 1; fi
        } < "$3"
        ;;
    checks)
        jq -e '
          .check_runs as $runs |
          ["Verify","Containerize","Hadolint","Analyze","Passive fixture checks","SonarCloud Code Analysis"] |
          all(.[]; . as $name |
            (if $name == "SonarCloud Code Analysis" then "sonarqubecloud" else "github-actions" end) as $app |
            [$runs[] | select(.name == $name and .app.slug == $app)] |
            length > 0 and all(.[]; .status == "completed" and .conclusion == "success"))
        ' >/dev/null
        ;;
    wait-main)
        # SonarCloud and passive checks run independently of CI.
        for attempt in {1..60}; do
            [[ $(gh api "repos/$GITHUB_REPOSITORY/commits/main" --jq .sha) == "$GITHUB_SHA" ]] || exit 1
            if bash "$0" main; then exit 0; fi
            sleep 15
        done
        echo 'All six checks must pass on current main before publication.' >&2
        exit 1
        ;;
    main)
        [[ $GITHUB_REF == refs/heads/main && $GITHUB_REPOSITORY == mitanuriel/DarkVessels ]] || exit 2
        [[ $GITHUB_SHA =~ ^[a-f0-9]{40}$ ]] || exit 2
        tip=$(gh api "repos/$GITHUB_REPOSITORY/commits/main" --jq .sha) || exit 1
        [[ $tip == "$GITHUB_SHA" ]] || exit 1
        gh api "repos/$GITHUB_REPOSITORY/commits/$GITHUB_SHA/check-runs?per_page=100" |
            bash "$0" checks
        ;;
    *) exit 2 ;;
esac
