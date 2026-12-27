# Release and recovery on one VM

[Production settings](production.md) · [Change 007](../../specs/changes/007-deployment/plan.md) · [Evidence](../thesis/logbook.md#release-and-recovery-rehearsal)

Use these instructions only after the owner approves the target and release. A PR runs offline verification. Merging to main or starting CI manually on main requests an automatic deployment. Only the owner promotes develop to main. Keep the fixture profile and never load local development volumes on the server.

## One-time preparation

1. Confirm a fresh x86-64 Ubuntu 24.04 host, adequate free space for both release generations, the database and backup working files, and an unused 172.30.71.0/28 subnet. Patch the OS and enable security updates. Verify console recovery and key-only administrative login from a second session before disabling password and direct root login. Use a separate administrator. Treat Docker access as root access.
2. For the private VM, follow [temporary IP-only HTTPS](#temporary-ip-only-https). Restrict SSH and HTTPS to the approved operator route. The Mac initiates the connection. GitHub-hosted runners need no inbound access. Check both IP families externally, including 5432, 5055 and 8080. Docker can bypass host firewall rules. Permit required outbound DNS, HTTPS, Git SSH and time sync. Defer public DNS and public ingress until separately approved.
3. Install [Docker Engine and Compose](https://docs.docker.com/engine/install/ubuntu/) from the signed Docker repository. Install git, jq, curl, gnupg, openssh-client and util-linux. Use Compose 2.24.4 or newer for the rehearsal override. Create a dedicated local user with a locked password, a standard shell and Docker access. Run the following as the administrator on the approved host only.

```bash
sudo adduser --disabled-password --gecos "" dvdeploy
sudo usermod -aG docker dvdeploy
sudo -iu dvdeploy
umask 077
mkdir -p "$HOME/dv" "$HOME/.ssh"
chmod 700 "$HOME/dv" "$HOME/.ssh"
```

4. As dvdeploy, configure a repository-specific read-only deploy key and verify the GitHub host fingerprint independently. Clone the private repository with `git clone --single-branch --branch main git@github.com:mitanuriel/DarkVessels.git ~/dv/source`. Check the approved commit locally. For initial provisioning only, use temporary read-only GHCR authentication in a protected Docker configuration and remove it after use. The upgrade service requires an empty default Docker login. No write token belongs on the VM.
5. Create `~/dv/production.env` mode 0600 outside Git. Include only DV_HOST and the three DV_DB_* variables from the [template](../../.env.production.example). Use independent random hex values. Keep a separate secure record of these settings. The release manifest supplies the four image references. Never change roles or credentials as part of a routine deployment.
6. On the Mac keep a passphrase-protected encryption key and separate protected recovery copy. Export only the public key with `gpg --armor --export FINGERPRINT`. Import it as dvdeploy and independently verify the full 40-character fingerprint. Prepare two different Ed25519 SSH keys for deployment and operator backup. Keep the latter private key only on the Mac. As dvdeploy provide only the corresponding public key files to the [installer](../../deploy/setup-server.sh).

```bash
bash ~/dv/source/deploy/setup-server.sh "$FINGERPRINT" "$RELEASE_PUB" "$BACKUP_PUB"
```

The installer requires a new account without authorized_keys. It installs a fixed [gateway](../../deploy/gateway.sh) and restricts both keys by forced command. Verify a generic remote shell and port forwarding are refused. Configure a Mac SSH alias `dv-backup` with User dvdeploy, IdentitiesOnly yes, the backup key and a verified host key. Keep the administrator's access separate. Update the installed gateway only after separate review. Check disk space and restrict access to temporary files, Docker volumes and the server's filesystem. Database dumps and key files exist briefly as plaintext before encryption and during recovery. Use protected encrypted storage for this work.

## Configure GitHub before first use

- Configure [environments](https://docs.github.com/en/actions/how-tos/deploy/configure-and-manage-deployments/manage-environments) named `registry` and `production` for main only. Require review where supported. Verify plan support for a private repository before enabling anything. Keep credentials unset until restrictions are verified. Protect main and review changes to workflows, Dockerfiles and deployment scripts.
- For registry, check that each ghcr.io/mitanuriel/darkvessels-{web,worker,migrator,postgis} package is absent or private with appropriate repository access. Newly published GHCR packages default to private. Confirm package creation and Actions write access, then set the environment variable GHCR_PRIVATE_CONFIRMED to true. A private repository alone does not guarantee visibility of existing packages. Verify privacy again after publication.
- Keep SSH and backup credentials off GitHub. The production job uses a read-only token and waits for the private service to confirm this commit, run and attempt. Any required environment approval still applies.

The [publisher](../../deploy/publish.sh) creates a private directory under `RUNNER_TEMP` for Docker configuration. It maps only `ghcr.io` to a [credential helper](../../deploy/ghcr-credential.sh) that reads the existing job identity on demand for push and Buildx inspection. On exit the publisher removes its temporary directory. If lookup fails, check the job identity, helper execution and Buildx availability. Never print the helper response or add a fallback login. The Mac uses its own read-only registry credential.

## Release procedure

1. The owner merges into main or manually runs [Continuous Integration](../../.github/workflows/ci.yml) on main. Both actions can update the VM. Pull requests and develop pushes cannot. The [CD workflow](../../.github/workflows/cd.yml) accepts a successful run of that CI file from this repository and verifies the exact current main revision. It waits up to 15 minutes for the independent checks. Verify, Containerize, Hadolint, Analyze, passive fixture checks and the SonarCloud gate must all pass.
2. The registry job builds and tests four AMD64 images, rechecks main, publishes by digest and archives images.env. Keep the corresponding packages available while retained backups depend on them. Publication alone does not establish a healthy deployment.
3. The production job checks the manifest and waits up to 15 minutes for the Mac to report the result. The Mac must pick up the request within five minutes and begin the gateway handoff within ten. Keep the computer awake, signed in and connected to the approved private route. The service verifies the CI attempt, publication, current main, artifact checksum and all four references. It authenticates to GHCR through the pinned private route, preloads the images and checks the PostgreSQL base and initialization SQL. A changed base or runtime configuration requires compatibility review.
4. The Mac prepares and verifies a fresh encrypted backup while writes are paused. It rechecks the request and main before sending the manifest and receipt through the restricted release gateway. The gateway checks compatibility, migrates, starts services and requires successful HTTPS responses. The service verifies the installed manifest, fixture policy and running images before posting success. The GitHub release and version tag remain separate owner decisions.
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

6. From the approved route verify the certificate, login, organization isolation, fixture checkout and saved result after restart. Check restricted ports independently. For a separately approved public release also verify DNS, HTTP redirect and public TLS from a different network. Record the release SHA, image references, checks, operator, elapsed time, downtime and redacted results. Never record cookies or secrets.

## Private deployment service on the operator Mac

This service supports an existing installation. Treat the ability to merge into main as production access. Review all scripts, migrations, image definitions and workflows before promotion. The Mac runs a locally reviewed copy of its scripts. It never checks out a workflow's source, executes a downloaded job or registers as a general GitHub runner. The VM still executes release scripts from approved main. Keep the provider firewall private.

### Prerequisites

- The signed-in owner needs GitHub CLI access to read private workflow artifacts and checks and to post commit statuses. Use Homebrew gh, GnuPG and PostgreSQL 18 tools plus macOS jq, Bash, Keychain and OpenSSH. Configure the private backup directory, recovery key and operator helper at ~/.darkvessels-prod/verified-backup. Its check mode must succeed without interaction, and prepare must call [backup-mac.sh](../../deploy/backup-mac.sh) and retain the verified archive in ~/DarkVessels-backups.
- Pin all three SSH aliases. Use dv-release for the forced release command, dv-backup for backup and recovery, and dv-preview for the existing operator connection with forwarding disabled during checks. The last connection needs noninteractive sudo as dvdeploy for temporary registry access and independent verification. Restrict access to the Mac and that administrator key. The login service does not provision these accounts.
- Store a classic GitHub token with only read:packages in the dedicated DarkVessels GHCR read Keychain entry for the repository owner. Renew it before expiration. Keep the VM deployment account's default Docker login empty. The private service lends the gateway a short-lived link to a RAM-backed configuration and removes it on exit. Check for a stale link after an interrupted session. No registry write token belongs on the VM.

### Install and operate

Run the following from the reviewed checkout. Installation refuses to overwrite a service. The LaunchAgent checks this repository once per minute while the user is signed in. It suppresses idle sleep during a check and upgrade. Sleep between checks, loss of network, a locked Keychain or an expired credential can prevent completion.

```bash
bash deploy/mac/install.sh
launchctl print "gui/$(id -u)/com.darkvessels.private-deploy"
```

Check the Actions run and the private service logs in ~/.darkvessels-prod/service. A successful response must come from the owner under the matching darkvessels/hetzner/run/attempt status. GitHub-hosted wait time uses Actions minutes. Each run attempt has a single local claim directory. For a missed request or a failure, first inspect the server's current revision, pending backup and failed marker. If preparation failed, follow the backup and recovery procedures below. If the gateway acknowledgement was lost, verify the installed revision before taking any action. Never assume that a timeout cancelled a remote change. Once safe, start a new main CI run. Rerunning only the deploy job cannot reuse an earlier attempt's artifact.

To stop the service when idle, run `launchctl bootout "gui/$(id -u)/com.darkvessels.private-deploy"`. Move its plist from ~/Library/LaunchAgents and the service directory to a private archive to disable it across logins. Review changes and reinstall explicitly. New commits never update the installed service themselves. Keep backup archives and receipts.

## Temporary IP-only HTTPS

For a private preview before DNS, use the approved IPv4 address as `DV_HOST` and restrict TCP 443 to a trusted source at the provider. Keep the database and application ports closed. Clients using a literal IP may omit SNI. Caddy uses the configured host as the fallback TLS server name. Its [local certificate authority](https://caddyserver.com/docs/automatic-https#local-https) is private. Export only the public root certificate through verified administrative SSH when Caddy starts and pin it for the operator and deployment health checks. Never skip certificate checks. For the public release configure DNS, switch to the registered hostname, remove the preview-specific curl CA setting and recheck public TLS, redirects and firewall access.

## Encrypted backups to the operator Mac

Run from the repository root with GnuPG and SSH installed. Choose a private, encrypted directory outside Git and cloud sync. For a separate manual backup, first ensure the automated service is idle. Use prepare only for a coordinated update or rollback.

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
