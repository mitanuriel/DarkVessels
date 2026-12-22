#!/usr/bin/env bash
# End-to-end Mac orchestration with synthetic data. Never call system security,
# SSH, a real deployment helper, GitHub or external URLs from this test.
set -euo pipefail
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
export HOME="$work" PATH="$work/bin:/usr/bin:/bin" GITHUB_SHA="$(printf '%040d' 1)"
export DV_RUN_DIR="$work/request"
mkdir -p "$DV_RUN_DIR" "$work/bin" "$work/.darkvessels-prod" "$work/DarkVessels-backups"
cp "$1/valid" "$DV_RUN_DIR/images.env"
cp deploy/check-release.sh deploy/mac/{upgrade,registry,verify-vm}.sh "$work/"
cd "$work"
cat >poll.sh <<'STUB'
#!/usr/bin/env bash
if [[ "$MODE" == stale && -f "$HOME/prepared" ]]; then exit 1; fi
STUB
cat >bin/ssh <<'STUB'
#!/usr/bin/env bash
set -eu
case "$*" in
    *"dv-preview sudo -n -Hu dvdeploy head"*) echo "DV_REVISION=$GITHUB_SHA" ;;
    *"dv-preview sudo -n -Hu dvdeploy bash -c"*)
        cat >/dev/null
        test "$MODE" != pull-failed
        echo 'Registry ready'
        for n in {1..100}; do if test -s "$HOME/events"; then break; fi; sleep 0.1; done
        echo 'Registry cleared' ;;
    *"dv-backup resume") echo resume >>"$HOME/events" ;;
    *"dv-release deploy "*)
        test "${!#}" = "deploy $GITHUB_SHA $(shasum -a 256 "$HOME/data" | cut -d' ' -f1)"
        cmp -s - "$DV_RUN_DIR/images.env"
        echo gateway >>"$HOME/events"
        test "$MODE" != uncertain
        echo "Healthy release DV_REVISION=$GITHUB_SHA" ;;
    *"dv-preview sudo -n -Hu dvdeploy bash -s -- "*)
        cat >/dev/null
        test "$MODE" != unhealthy
        echo verified >>"$HOME/events" ;;
    *) exit 99 ;;
esac
STUB
cat >.darkvessels-prod/verified-backup <<'STUB'
#!/usr/bin/env bash
set -eu
test "$1" != check || exit 0
test "$1" = prepare
touch "$HOME/prepared"
receipt=$(shasum -a 256 "$HOME/data" | cut -d' ' -f1)
file="$HOME/DarkVessels-backups/darkvessels-now-$receipt.tar.gpg"
cp "$HOME/data" "$file"
if [[ $MODE == tampered ]]; then echo x >>"$file"; fi
echo "Verified encrypted backup $file"
echo "SHA-256 $receipt"
STUB
cat >bin/curl <<'STUB'
#!/usr/bin/env bash
cat >/dev/null
if [[ $MODE == broad ]]; then echo 'X-OAuth-Scopes: repo, read:packages'; else echo 'X-OAuth-Scopes: read:packages'; fi
STUB
printf '#!/bin/sh\necho dummy\n' >bin/security
printf '#!/bin/sh\ncat "$HOME/data"\n' >bin/gpg
printf '#!/bin/sh\ncat\n' >bin/pg_restore
chmod +x bin/* .darkvessels-prod/verified-backup
cp "$DV_RUN_DIR/images.env" .
mkdir keys
touch keys/key-aaa.xml
tar -cf keys.tar -C keys .
echo 'TABLE DATA public purchase_orders dummy' >darkvessels.dump
echo 'TABLE DATA public AspNetUsers dummy' >darkvessels_identity.dump
tar -cf data images.env keys.tar darkvessels.dump darkvessels_identity.dump
export MODE
for MODE in broad pull-failed stale tampered uncertain unhealthy ok; do
    : > events
    rm -f prepared "$DV_RUN_DIR/registry.log"
    if bash upgrade.sh; then
        [[ $MODE == ok ]] || exit 1
    else
        [[ $MODE != ok ]] || exit 1
    fi
    case "$MODE" in
        broad|pull-failed) [[ ! -f prepared && ! -s events ]] || exit 1 ;;
        stale|tampered) [[ $(cat events) == resume ]] || exit 1 ;;
        unhealthy|uncertain) [[ $(cat events) == gateway ]] || exit 1 ;;
        ok) [[ $(tr '\n' ' ' <events) == "gateway verified " ]] || exit 1 ;;
        *) exit 1 ;;
    esac
    sleep 0.2
done
echo 'Private upgrade simulation passed'
