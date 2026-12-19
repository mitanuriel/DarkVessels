#!/usr/bin/env bash
# Restore only to a new, loopback-only project on an isolated engine.
set -euo pipefail
source deploy/stack.sh
[[ $DV_PROJECT =~ ^dv-test-restore-[a-z0-9]+$ && $# == 2 && $2 =~ ^[0-9a-f]{64}$ ]] || exit 2
[[ $(shasum -a 256 "$1" | awk '{print $1}') == "$2" ]] || { echo "Backup checksum mismatch." >&2; exit 1; }
volumes=$(docker volume ls -q)
containers=$(dc ps -aq)
if grep -q "^${DV_PROJECT}_" <<<"$volumes" || [[ -n $containers ]]; then
    echo "Refusing to overwrite an existing project." >&2
    exit 1
fi
[[ $(dc config --format json | jq -r '.services.proxy.environment.DV_HOST') == localhost ]]
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
gpg --decrypt "$1" | tar -C "$work" -xf - darkvessels.dump darkvessels_identity.dump keys.tar images.env
cmp "$work/images.env" "$DV_IMAGES"
db_start
for db in darkvessels darkvessels_identity; do
    # Keep the wrapper's bootstrap databases intact. PostGIS has already created
    # extension schemas there, so restore the full dump into its own database.
    dc exec -T postgis psql -X -v ON_ERROR_STOP=1 -U darkvessels -d postgres \
        -c "ALTER DATABASE $db RENAME TO ${db}_bootstrap;"
    dc exec -T postgis pg_restore -U darkvessels --create --exit-on-error \
        --dbname=postgres <"$work/$db.dump"
done
db_grants
dc create --no-build --pull never web
pg=$(docker inspect "$(dc ps -q postgis)" --format '{{.Image}}')
docker run -i --rm --network none --user 0:0 --volumes-from "$(dc ps -aq web)" \
    --entrypoint tar "$pg" -C /home/app/.aspnet/DataProtection-Keys -xpf - <"$work/keys.tar"
echo "Isolated restoration completed in ${SECONDS}s. Application services remain stopped."
