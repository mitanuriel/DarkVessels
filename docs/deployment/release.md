# Release and recovery on one VM

[Production settings](production.md) · [Change 007](../../specs/changes/007-deployment/plan.md) · [Evidence](../thesis/logbook.md#release-and-recovery-rehearsal)

Use these instructions only after the owner approves the target and release. A PR runs offline verification. A merge to main does not publish or deploy. Keep the fixture profile and never load local development volumes on the server.

## One-time preparation

1. Confirm a fresh x86-64 Ubuntu 24.04 host, adequate free space for both release generations, the database and backup working files, and an unused 172.30.71.0/28 subnet. Patch the OS and enable security updates. Verify console recovery and key-only administrative login from a second session before disabling password and direct root login. Use a separate administrator. Treat Docker access as root access.
2. Point one DNS A record at the server. Add AAAA only after verifying IPv6. Allow inbound TCP 80/443 at the provider firewall. Restrict SSH to trusted operator addresses and an approved runner route. Check both IP families externally, including 5432, 5055 and 8080. Docker can bypass host firewall rules. Permit required outbound DNS, HTTPS, Git SSH and time sync. Standard hosted runner addresses can change. Arrange controlled SSH ingress such as a temporary single-runner rule with independently verified source IP or a dedicated runner with fixed egress before deploying. Never open SSH globally to work around an allowlist.
3. Install [Docker Engine and Compose](https://docs.docker.com/engine/install/ubuntu/) from the signed Docker repository. Install git, jq, curl, gnupg, openssh-client and util-linux. Use Compose 2.24.4 or newer for the rehearsal override. Create a dedicated local user with a locked password, a standard shell and Docker access. Run the following as the administrator on the approved host only.

```bash
sudo adduser --disabled-password --gecos "" dvdeploy
sudo usermod -aG docker dvdeploy
sudo -iu dvdeploy
umask 077
mkdir -p "$HOME/dv" "$HOME/.ssh"
chmod 700 "$HOME/dv" "$HOME/.ssh"
```

4. As dvdeploy, configure a repository-specific read-only deploy key and verify the GitHub host fingerprint independently. Clone the private repository with `git clone --single-branch --branch main git@github.com:mitanuriel/DarkVessels.git ~/dv/source`. Check the approved commit locally. Configure read-only GHCR login with a package-scoped classic token, via `docker login ghcr.io -u USER --password-stdin` and a protected credential store. No write token belongs on the VM.
5. Create `~/dv/production.env` mode 0600 outside Git. Include only DV_HOST and the three DV_DB_* variables from the [template](../../.env.production.example). Use independent random hex values. Keep a separate secure record of these settings. The release manifest supplies the four image references. Never change roles or credentials as part of a routine deployment.
6. On the Mac keep a passphrase-protected encryption key and separate protected recovery copy. Export only the public key with `gpg --armor --export FINGERPRINT`. Import it as dvdeploy and independently verify the full 40-character fingerprint. Prepare two different Ed25519 SSH keys for deployment and operator backup. Keep the latter private key only on the Mac. As dvdeploy provide only the corresponding public key files to the [installer](../../deploy/setup-server.sh).

```bash
bash ~/dv/source/deploy/setup-server.sh "$FINGERPRINT" "$RELEASE_PUB" "$BACKUP_PUB"
```

The installer requires a new account without authorized_keys. It installs a fixed [gateway](../../deploy/gateway.sh) and restricts both keys by forced command. Verify a generic remote shell and port forwarding are refused. Configure a Mac SSH alias `dv-backup` with User dvdeploy, IdentitiesOnly yes, the backup key and a verified host key. Keep the administrator's access separate. Update the installed gateway only after separate review. Check disk space and restrict access to temporary files, Docker volumes and the server's filesystem. Database dumps and key files exist briefly as plaintext before encryption and during recovery. Use protected encrypted storage for this work.

## Configure GitHub before first use

- Configure [environments](https://docs.github.com/en/actions/how-tos/deploy/configure-and-manage-deployments/manage-environments) named `registry` and `production` for main only. Require review where supported. Verify plan support for a private repository before enabling anything. Keep credentials unset until restrictions are verified. Protect main and review changes to workflows, Dockerfiles and deployment scripts.
- For registry, check that each ghcr.io/mitanuriel/darkvessels-{web,worker,migrator,postgis} package is absent or private with appropriate repository access. Newly published GHCR packages default to private. Confirm package creation and Actions write access, then set the environment variable GHCR_PRIVATE_CONFIRMED to true. A private repository alone does not guarantee visibility of existing packages. Verify privacy again after publication.
- For production set variable DEPLOY_HOST to the SSH hostname, secret DEPLOY_KNOWN_HOSTS to the independently verified host record and secret DEPLOY_SSH_KEY to the dedicated release private key. Set DEPLOY_ENABLED to true only once the network route, restrictions and recovery prerequisites have been verified. GitHub never receives a database password or a private decryption key.

## Release procedure

1. The owner promotes develop to main. Wait for Verify, Containerize, Hadolint, Analyze, Passive fixture checks and the SonarCloud quality gate on the exact revision. A push never releases anything. Open [Continuous Delivery and Deployment](../../.github/workflows/cd.yml) and select Run workflow on main. The default run needs no typed input. GitHub supplies the commit at dispatch. The workflow compares the checkout with that commit and checks that main still points to it. If main moves, wait for the newer checks and start a fresh run.
2. Leave `deploy` off and `receipt` blank for delivery only. The registry job builds and tests the Web, Worker, Migrator and PostGIS images. It publishes only the linux/amd64 manifests and checks each private package and remote image configuration. This single-platform [Docker push](https://docs.docker.com/reference/cli/docker/image/push/) excludes the multi-platform index and its attestations. Keep the revision, run ID and attempt, `images.env` artifact and previous digests outside Git before the artifact expires after 30 days. Keep the corresponding packages available while retained backups depend on them.
3. For a combined hosted run, first verify the runner route, pinned SSH key and enabled production environment. Check `deploy`. Use `INITIAL` only for an empty host. For an update, prepare the encrypted backup first and enter its 64-character lowercase SHA-256 in `receipt`. This pauses writes during the build. If publication fails during that window, verify the existing release is compatible and resume with the operator key. Never reuse an earlier receipt.
4. Production runs only after successful delivery. It downloads the manifest from its own publishing job, rechecks main, CI and all five entries, and sends it through the restricted release key. Registry write permission and production credentials belong to separate jobs. A missing digest, failed push or invalid receipt stops the run. The server verifies origin/main, pulls before migrations, applies both schemas and grants, and requires HTTPS 200 on liveness, readiness and login before promoting a release. For a trusted operator network use the alternative below with a delivery-only run.
5. For the first account use the [private account procedure](production.md#create-an-individual-account) from an administrator-controlled terminal as dvdeploy inside ~/dv/current. Combine the two files temporarily as follows.

```bash
(
  set -eu
  umask 077
  cd ~/dv/current
  settings=$(mktemp)
  trap 'rm -f "$settings"' EXIT
  { cat ~/dv/production.env; echo; cat images.env; } >"$settings"
  bash deploy/create-account.sh "$settings" example-user example-organization Buyer
)
```

6. From a different network verify DNS, HTTP redirect, certificate, restricted ports, login, organization isolation, fixture checkout and saved result after restart. Record the release SHA, image references, checks, operator, elapsed time, downtime and redacted results. Never record cookies or secrets.

## Delivery through the operator Mac

When hosted runners lack a trusted SSH route, leave `DEPLOY_ENABLED` unset. Keep the firewall restricted. Configure `dv-release` on the Mac with the verified host key, user `dvdeploy`, IdentitiesOnly, StrictHostKeyChecking and the dedicated release key. Never substitute the administrator or backup key.

Run from the root of the approved main checkout. Supply the numeric delivery-only run ID, the full approved SHA and the appropriate receipt. Keep the artifact in a private directory. For an update, download and verify the release before pausing writes, then repeat the checks with the fresh receipt. This alternative uses the same server gateway.

```bash
set -euo pipefail
umask 077
export GITHUB_REPOSITORY=mitanuriel/DarkVessels GITHUB_REF=refs/heads/main
export GITHUB_SHA="${REVISION:?}"
[[ ${RUN:?} =~ ^[0-9]+$ ]]
bash deploy/check-release.sh inputs "$GITHUB_SHA" "$(git rev-parse HEAD)" true "${RECEIPT:?}"
attempt=$(gh api "repos/$GITHUB_REPOSITORY/actions/runs/$RUN" |
  jq -er --arg sha "$GITHUB_SHA" 'select(.head_sha==$sha and .head_branch=="main" and
    .event=="workflow_dispatch" and .path==".github/workflows/cd.yml" and
    .conclusion=="success") | .run_attempt')
artifact="release-$RUN-$attempt"
folder=$(mktemp -d "$HOME/$artifact.XXXXXXXX")
gh run download "$RUN" -R "$GITHUB_REPOSITORY" --name "$artifact" --dir "$folder"
bash deploy/check-release.sh manifest "$GITHUB_SHA" "$folder/images.env"
bash deploy/check-release.sh main
ssh -T -o BatchMode=yes -o StrictHostKeyChecking=yes dv-release \
  "deploy $GITHUB_SHA $RECEIPT" < "$folder/images.env"
```

## Temporary IP-only HTTPS

For a private preview before DNS, use the approved IPv4 address as `DV_HOST` and restrict TCP 443 to a trusted source at the provider. Keep the database and application ports closed. Clients using a literal IP may omit SNI. Caddy uses the configured host as the fallback TLS server name. Its [local certificate authority](https://caddyserver.com/docs/automatic-https#local-https) is private. Export only the public root certificate through verified administrative SSH when Caddy starts and pin it for the operator and deployment health checks. Never skip certificate checks. For the public release configure DNS, switch to the registered hostname, remove the preview-specific curl CA setting and recheck public TLS, redirects and firewall access.

## Encrypted backups to the operator Mac

Run from the repository root with GnuPG and SSH installed. Choose a private, encrypted directory outside Git and cloud sync. There is no timer. Run either command as appropriate.

```bash
# On demand. Services restart after the archive is created.
bash deploy/backup-mac.sh dv-backup backup "$HOME/DarkVessels-backups"
# Immediately before an update or rollback. Leave writes paused.
bash deploy/backup-mac.sh dv-backup prepare "$HOME/DarkVessels-backups"
```

The [archive](../../deploy/archive.sh) contains two PostgreSQL custom dumps, the ASP.NET Data Protection key ring and images.env. Roles come from the matching bootstrap SQL and separate credentials. Caddy can reissue certificates. The [Mac helper](../../deploy/backup-mac.sh) checks decryption and member names before moving the encrypted file into place. Store the printed SHA-256 separately. A checksum identifies this backup and does not prove that a restore will succeed.

If transfer or verification fails, do not deploy. Check status and use `ssh dv-backup resume` if a preparation is pending and the old release is compatible. Take a new verified backup before retrying. Keep known-good copies until an owner-approved retention rule exists. A lost Mac or key can make recovery impossible. Changes since the last successful backup may be lost, with no bounded time interval.

## Database interruption

The [isolated rehearsal](rehearsal.md) observed a stale PostgreSQL connection after readiness had recovered. During an outage, pause user traffic. Confirm database health, then restart Web and Worker to discard failed connections before reopening access. On the managed host, use a trusted administrator session as dvdeploy. Confirm there is no pending release or backup, then load the current release.

```bash
cd ~/dv/current
export DV_PROJECT=darkvessels-production DV_CONFIG="$HOME/dv/production.env" DV_IMAGES="$PWD/images.env"
source deploy/stack.sh
dc ps
# Once the database reports healthy and traffic is paused
dc restart web worker
health
```

Check login, open a known saved result and confirm a new fixture selection reaches checkout. Check My orders before retrying an interrupted purchase. If any check fails, keep traffic paused and investigate. The endpoint probes alone cannot verify all pooled connections.

## Recovery

- For failed pulls or upgrades, check current, pending and failed under ~/dv. If schema and application data remain compatible, use `ssh dv-backup resume` to restart the last healthy release. For a bad but promoted release, first verify backward compatibility and run prepare again. Then run `ssh dv-backup "rollback $RECEIPT"` using the new checksum. Rollback requires the previous schema fingerprint and unchanged PostGIS digest. A matching schema cannot establish data compatibility. Review migration effects first. Do not retry INITIAL against partially initialized volumes.
- If compatibility is uncertain, keep writes stopped. Preserve the affected data. Recover to an isolated engine using a trusted backup and the corresponding source revision, image references and keys. Do not run migrations against the failed database or restore over it. Only the owner may authorize replacing the failed installation after reviewing the data-loss window.
- On a separate protected Mac Docker engine with no shared volumes, set the paths below to absolute paths. Use a fresh project suffix, DV_HOST=localhost and new test database passwords in the recovery config. Use the archived images.env from the corresponding verified release artifact. Pull all images by digest before recovery. Never run a database dump from an untrusted source.

```bash
export DV_PROJECT=dv-test-restore-unique01
export DV_CONFIG=/private/path/recovery.env DV_IMAGES=/private/path/images.env
export DV_CA=/private/path/local-root.crt
source deploy/stack.sh
dc pull
bash deploy/restore.sh "$BACKUP_FILE" "$RECEIPT"
start_app
# Wait for the local CA to be created, then verify the certificate.
dc exec -T proxy cat /data/caddy/pki/authorities/local/root.crt >"$DV_CA"
health
```

The [restore helper](../../deploy/restore.sh) checks the checksum, manifest and clean project. It preserves the wrapper-created bootstrap databases under separate names to avoid duplicate PostGIS extension schemas. It restores the original database names, permissions and key ownership. Record database recovery time separately from the time to working login and a reopened saved result. Test prior session continuity, sign-in, authorization and fixture results before any cutover.

[GHCR authentication and visibility](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-container-registry) · [Manual triggers](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow) · [Hosted runners](https://docs.github.com/en/actions/reference/runners/github-hosted-runners) · [PostgreSQL 17 dump](https://www.postgresql.org/docs/17/app-pgdump.html) · [Restore](https://www.postgresql.org/docs/17/app-pgrestore.html) · [GnuPG](https://www.gnupg.org/documentation/manuals/gnupg/Operational-GPG-Commands.html)
