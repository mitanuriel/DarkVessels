#!/usr/bin/env bash
# The private decryption key stays on this Mac. The host cannot log into the Mac.
set -euo pipefail
umask 077
[[ $# == 3 && $1 =~ ^[a-zA-Z0-9][a-zA-Z0-9.-]*$ && $2 =~ ^(prepare|backup)$ && $3 == /* ]] ||
    { echo "Usage: backup-mac.sh SSH_ALIAS prepare|backup /absolute/private/directory" >&2; exit 2; }
mkdir -p "$3"
work=$(mktemp -d "$3/.incoming.XXXXXXXX")
trap 'rm -rf "$work"' EXIT
ssh -T -o BatchMode=yes -o StrictHostKeyChecking=yes "$1" "$2" >"$work/data.gpg"
gpg --decrypt "$work/data.gpg" | tar -tf - >"$work/list"
for item in darkvessels.dump darkvessels_identity.dump keys.tar images.env; do
    grep -Fx "$item" "$work/list" >/dev/null
done
receipt=$(shasum -a 256 "$work/data.gpg" | awk '{print $1}')
file="$3/darkvessels-$(date -u +%Y%m%dT%H%M%SZ)-$receipt.tar.gpg"
mv "$work/data.gpg" "$file"
printf 'Verified encrypted backup %s\nSHA-256 %s\n' "$file" "$receipt"
if [[ $2 == prepare ]]; then
    echo "Writes remain paused. Supply this checksum to Deploy approved release or run ssh $1 resume."
fi
