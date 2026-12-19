#!/usr/bin/env bash
# First-time setup only. Run locally on the new host as dvdeploy.
set -euo pipefail
umask 077
[[ $(id -un) == dvdeploy && $HOME == /home/dvdeploy && $(uname -m) == x86_64 ]] || exit 2
[[ $# == 3 && $1 =~ ^[0-9A-Fa-f]{40}$ ]] || {
    echo 'Usage: setup-server.sh GPG_FINGERPRINT RELEASE_PUBLIC_KEY_FILE BACKUP_PUBLIC_KEY_FILE' >&2
    exit 2
}
state=$HOME/dv
[[ ! -e $state/gateway.sh && ! -e $HOME/.ssh/authorized_keys ]] || exit 1
[[ $(stat -c '%a:%U' "$state/production.env") == 600:dvdeploy ]] || exit 1
for tool in jq curl git gpg sha256sum flock docker ssh-keygen; do command -v "$tool" >/dev/null; done
docker info >/dev/null
docker compose version
gpg --batch --list-keys "$1" >/dev/null
git -C "$state/source" rev-parse --verify HEAD
read_key() {
    local type data comment
    ssh-keygen -lf "$1" >/dev/null
    read -r type data comment <"$1"
    [[ $type == ssh-ed25519 && $data =~ ^[a-zA-Z0-9+/=]+$ ]] || exit 1
    printf '%s %s' "$type" "$data"
}
release=$(read_key "$2")
operator=$(read_key "$3")
[[ $operator != "$release" ]] || exit 1
install -d -m 700 "$state" "$state/releases" "$HOME/.ssh"
install -m 700 "$state/source/deploy/gateway.sh" "$state/gateway.sh"
printf '%s\n' "$1" >"$state/recipient"
{
    printf 'restrict,command="/bin/bash %s/gateway.sh release" %s\n' "$state" "$release"
    printf 'restrict,command="/bin/bash %s/gateway.sh backup" %s\n' "$state" "$operator"
} >"$HOME/.ssh/authorized_keys"
echo 'Gateway installed. Verify restricted access before continuing.'
