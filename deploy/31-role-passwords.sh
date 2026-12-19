#!/usr/bin/env bash
# The PostgreSQL entrypoint sources non-executable initialization files.
# Scope shell settings to this bootstrap step. psql hashes each password locally.
(
    set +x
    set -euo pipefail
    if [[ -t 0 || -z "$DV_DB_RUNTIME" || -z "$DV_DB_MIGRATION" ||
          "$DV_DB_RUNTIME" == "$DV_DB_MIGRATION" ||
          "$DV_DB_RUNTIME" == *$'\n'* || "$DV_DB_MIGRATION" == *$'\n'* ]]; then
        echo 'Expected distinct, single-line database credentials at noninteractive initialization.' >&2
        exit 1
    fi
    printf '%s\n%s\n' "$DV_DB_RUNTIME" "$DV_DB_RUNTIME" |
        psql -X -w -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" -c '\password dv_runtime'
    printf '%s\n%s\n' "$DV_DB_MIGRATION" "$DV_DB_MIGRATION" |
        psql -X -w -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" -c '\password dv_migration'
)
