#!/usr/bin/env bash
# Install once by hand from a locally reviewed checkout. Never invoked by CI.
set -euo pipefail
umask 077
cd "$(dirname "$0")"
label=com.darkvessels.private-deploy
store="$HOME/.darkvessels-prod"
app="$store/service"
plist="$HOME/Library/LaunchAgents/$label.plist"
domain="gui/$(id -u)"
[[ $(uname -s) == Darwin && -x "$store/verified-backup" && ! -e $app && ! -e $plist ]] ||
    { echo "Expected the provisioned Mac and no previous service installation." >&2; exit 1; }
launchctl print "$domain" >/dev/null
export PATH="/opt/homebrew/opt/postgresql@18/bin:/opt/homebrew/bin:/usr/bin:/bin:/usr/sbin:/sbin"
for tool in jq gh gpg ssh pg_restore security caffeinate unzip; do command -v "$tool" >/dev/null; done
gh api user --jq .login | grep -Fxq mitanuriel
mkdir -p "$HOME/Library/LaunchAgents"
mkdir "$app"
for file in poll.sh upgrade.sh registry.sh verify-vm.sh ../check-release.sh; do
    bash -n "$file"
    install -m 500 "$file" "$app/"
done
/usr/bin/python3 - "$label" "$app" "$plist" <<'PY'
import os
import plistlib
import sys
label, app, plist = sys.argv[1:]
config = {
    "Label": label,
    "ProgramArguments": ["/usr/bin/caffeinate", "-i", "/bin/bash", app + "/poll.sh"],
    "WorkingDirectory": app,
    "RunAtLoad": True,
    "StartInterval": 60,
    "EnvironmentVariables": {"PATH": os.environ["PATH"], "HOME": os.environ["HOME"]},
    "StandardOutPath": app + "/activity.log",
    "StandardErrorPath": app + "/errors.log",
    "Umask": 0o077,
}
with open(plist, "xb") as target:
    plistlib.dump(config, target)
PY
plutil -lint "$plist"
launchctl bootstrap "$domain" "$plist"
launchctl print "$domain/$label" >/dev/null
echo "Registered $label for this login."
