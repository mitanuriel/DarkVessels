#!/usr/bin/env bash
# One restore for both CI and the standalone audit. Exit 2 means incomplete evidence.
set -eu
for attempt in 1 2; do
    status=0
    output=$(dotnet restore DarkVessels.sln --force --no-http-cache -warnaserror \
        -p:NuGetAudit=true -p:NuGetAuditMode=all -p:NuGetAuditLevel=low \
        -p:ReportAudit=true 2>&1) || status=$?
    printf '%s\n' "$output"
    if [[ "$output" =~ NU190[05] ]]; then
        echo "Advisory source unavailable (attempt $attempt of 2)." >&2
        continue
    fi
    if (( status != 0 )); then exit 1; fi
    if [[ "$output" =~ Audited\ projects:\ ([1-9][0-9]*)/([0-9]+) ]] &&
        [[ "${BASH_REMATCH[1]}" == "${BASH_REMATCH[2]}" ]]; then
        exit 0
    fi
    echo "Missing or incomplete NuGet audit coverage." >&2
    exit 2
done
exit 2
