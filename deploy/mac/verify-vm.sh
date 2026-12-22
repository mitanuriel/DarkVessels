#!/usr/bin/env bash
# Check the installed release independent of the publishing and gateway responses.
set -euo pipefail
cd "$HOME/dv"
[[ ! -e failed && ! -e pending && $(sha256sum current/images.env | cut -d' ' -f1) == "$1" ]] || exit 1
export DV_PROJECT=darkvessels-production DV_CONFIG="$HOME/dv/production.env" DV_IMAGES="$HOME/dv/current/images.env"
cd current
source deploy/stack.sh
health
for service in web worker postgis proxy; do
    id=$(dc ps -q "$service")
    expected=$(dc config --format json | jq -er --arg s "$service" '.services[$s].image')
    image=$(docker image inspect --format '{{.Id}}' "$expected")
    docker inspect "$id" | jq -e --arg image "$image" --arg s "$service" '
       .[0] | .State.Running and .Image==$image and
       (if ($s=="web" or $s=="worker") then (.Config.Env |
        index("SourcePolicy__Mode=Fixture")!=null and index("SourcePolicy__LiveEnabled=false")!=null)
        else true end)' >/dev/null
done
