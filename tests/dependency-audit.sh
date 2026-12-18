#!/usr/bin/env bash
# SEC-SCA-01: simulated restore only. No package or network access.
set -eu
check() (
    expected=$1
    export report=$2
    export code=$3
    dotnet() { echo "$report"; return "$code"; }
    export -f dotnet
    actual=0
    bash scripts/audit-nuget.sh || actual=$?
    test "$actual" = "$expected"
)
check 0 'Audited projects: 8/8' 0
check 1 'NU1902 direct' 1
check 1 'NU1903 transitive' 1
check 2 'NU1900 unavailable' 1
check 2 'NU1905 missing database' 1
check 2 'Audited projects: 7/8' 0
check 2 'Audited projects: 0/0' 0
check 2 'No coverage evidence' 0
check 1 'Other restore error' 1
