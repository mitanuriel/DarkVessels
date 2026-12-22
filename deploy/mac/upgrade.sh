#!/usr/bin/env bash
# Called by poll.sh, in the reviewed service directory. Never source images.env.
set -euo pipefail
umask 077
state="$HOME/.darkvessels-prod"
manifest="$DV_RUN_DIR/images.env"
ssh_opts=(-T -o BatchMode=yes -o StrictHostKeyChecking=yes -o UpdateHostKeys=no
          -o ConnectTimeout=10 -o ServerAliveInterval=20 -o ServerAliveCountMax=5)
admin() {
    ssh "${ssh_opts[@]}" -o ClearAllForwardings=yes dv-preview "$@"
}
# The service handles updates only. Require a live, known starting revision.
previous=$(admin 'sudo -n -Hu dvdeploy head -1 /home/dvdeploy/dv/current/images.env')
[[ $previous =~ ^DV_REVISION=[0-9a-f]{40}$ ]] || exit 1
previous=${previous#DV_REVISION=}
"$state/verified-backup" check >/dev/null 2>&1
command -v pg_restore >/dev/null
bash check-release.sh manifest "$GITHUB_SHA" "$manifest"

# The scripts and aliases are local. Only validated digests and hex IDs are arguments.
images=()
while IFS='=' read -r name value; do
    if [[ $name == DV_*_IMAGE ]]; then images+=("$value"); fi
done <"$manifest"
[[ ${#images[@]} == 4 ]] || exit 1
printf -v command 'sudo -n -Hu dvdeploy bash -c %q registry' "$(cat registry.sh)"
for item in "$GITHUB_SHA" "${images[@]}"; do
    printf -v command '%s %q' "$command" "$item"
done
# A deployment token may only read packages. Reject changed or expired scopes.
registry_key() {
    security find-generic-password -s "DarkVessels GHCR read" -a mitanuriel -w
}
registry_key | awk 'NF==1 {print "Authorization: Bearer " $0}' |
    curl -q --header @- -fsS --max-time 20 --dump-header - --output /dev/null https://api.github.com/user |
    awk 'tolower($1)=="x-oauth-scopes:" {sub(/\r$/,""); if ($0 ~ /: read:packages$/) ok=1} END{exit !ok}'
registry_key | admin "$command" >"$DV_RUN_DIR/registry.log" &
login_pid=$!
for n in {1..150}; do
    if grep -Fxq 'Registry ready' "$DV_RUN_DIR/registry.log"; then break; fi
    kill -0 "$login_pid" 2>/dev/null || exit 1
    sleep 1
done
grep -Fxq 'Registry ready' "$DV_RUN_DIR/registry.log"
bash poll.sh recheck
# A pre-deployment abort resumes only the compatible prior release. An uncertain
# submission needs inspection, never a blind second deployment or data restore.
armed=0
resume_on_abort() {
    if [[ $armed == 1 ]]; then
        echo 'Backup interrupted. Requesting compatible resume.' >&2
        ssh "${ssh_opts[@]}" dv-backup resume </dev/null >/dev/null 2>&1 || echo 'Inspect gateway state immediately.' >&2
    fi
}
trap resume_on_abort EXIT
if ! result=$("$state/verified-backup" prepare 2>/dev/null); then
    echo 'Preparation failed. Check gateway state before retrying.' >&2
    exit 1
fi
armed=1
receipt=$(printf '%s\n' "$result" | awk '/^SHA-256 / {print $2}')
archive=$(printf '%s\n' "$result" | sed -n 's/^Verified encrypted backup //p')
[[ $receipt =~ ^[0-9a-f]{64}$ && $archive == "$HOME"/DarkVessels-backups/darkvessels-*-"$receipt".tar.gpg ]] || exit 1
[[ $(shasum -a 256 "$archive" | cut -d' ' -f1) == "$receipt" ]] || exit 1
export GNUPGHOME="$state/gnupg"
part() {
    local member=$1
    gpg --quiet --batch --pinentry-mode error --decrypt "$archive" 2>/dev/null | tar -xOf - "$member"
}
part images.env >"$DV_RUN_DIR/before.env"
bash check-release.sh manifest "$previous" "$DV_RUN_DIR/before.env"
part darkvessels.dump | pg_restore -l | grep -F 'TABLE DATA public purchase_orders ' >/dev/null
part darkvessels_identity.dump | pg_restore -l | grep -F 'TABLE DATA public AspNetUsers ' >/dev/null
part keys.tar | tar -tf - | grep -E '^\./key-[a-f0-9-]+\.xml$' >/dev/null
printf '%s\n' "$receipt" >"$DV_RUN_DIR/backup-receipt.sha256"
bash check-release.sh inputs "$GITHUB_SHA" "$(head -1 "$manifest" | cut -d= -f2)" true "$receipt"
bash poll.sh recheck
kill -0 "$login_pid"
armed=0
if ! ssh "${ssh_opts[@]}" dv-release "deploy $GITHUB_SHA $receipt" <"$manifest" 2>&1 |
    grep -Fx "Healthy release DV_REVISION=$GITHUB_SHA" >/dev/null; then
    echo 'Deployment unconfirmed. Inspect current, pending and failed before recovery.' >&2
    exit 1
fi
wait "$login_pid"
grep -Fxq 'Registry cleared' "$DV_RUN_DIR/registry.log"
digest=$(shasum -a 256 "$manifest" | cut -d' ' -f1)
[[ $digest =~ ^[0-9a-f]{64}$ ]] || exit 1
admin "sudo -n -Hu dvdeploy bash -s -- $digest" <verify-vm.sh
