# Production profile and Identity bootstrap

[Change 007](../../specs/changes/007-deployment/specs.md) · [Acceptance scenarios](../../specs/verification/acceptance-catalogue.md#deployment--change-007) · [Verification record](../thesis/logbook.md)

## Isolation and prerequisites

Use [compose.production.yml](../../compose.production.yml) **alone**, from the repository root. Its default project is `darkvessels-production`. Use a clean host and new volumes. Never reuse the local demonstration project name or import its accounts. Check for COMPOSE_PROJECT_NAME overrides. The original [local profile](../../compose.yml) remains fixture-only and can create seeded accounts. Do not layer these two files.

Use a protected environment file outside version control (mode 0600) based on [.env.production.example](../../.env.production.example). Set DV_HOST to a single bare DNS hostname under your control for public releases. See the [private IP preview](release.md#temporary-ip-only-https) for the temporary restricted configuration. Supply tested linux/amd64 image digests for Web, Worker, Migrator and the project's [PostGIS wrapper](../../docker/postgis/Dockerfile). The wrapper creates the second database before [role initialization](../../deploy/30-roles.sql) and [noninteractive password setup](../../deploy/31-role-passwords.sh). The latter uses [psql password handling](https://www.postgresql.org/docs/17/app-psql.html) to hash passwords before sending them to PostgreSQL. Upstream PostGIS alone omits this step. Caddy is pinned by digest. Verify updates in the isolated rehearsal before changing the pin. The edge subnet 172.30.71.0/28 must be unused. Web uses 172.30.71.3 and Caddy uses 172.30.71.2. If the subnet changes, update both addresses and the trusted peer. Assign both explicitly because Web starts before Caddy and could take its address.

Use distinct random database passwords, for example 32 random bytes encoded as hex per value. Do not paste credentials into chat, Git, screenshots or shell history. Keep interactive application passwords separate. Compose injects database credentials as environment variables. Host and Docker administrators can inspect them. Restrict Docker access and avoid printing expanded config. The key-ring volume persists authentication keys. Protect it at rest and in encrypted backups before public use.

## First installation on new storage

Use the [release and recovery procedure](release.md) for a managed installation. The following commands explain the individual steps for a standalone rehearsal with one combined environment file. Do not mix standalone startup with the managed gateway on the same host. Stop on any error. Verify image provenance and a recovery point before subsequent releases.

```bash
set -e
export DV_ENV=/secure/path/production.env
dv_compose() {
    docker compose --env-file "$DV_ENV" -f compose.production.yml --profile maintenance "$@"
}
dv_compose config --quiet
dv_compose pull
dv_compose up -d --wait postgis
dv_compose run --rm migrator
dv_compose run --rm identity
dv_compose exec -T postgis psql -X -v ON_ERROR_STOP=1 -U darkvessels -d darkvessels < deploy/grants.sql
dv_compose up -d web worker
```

The two one-shot jobs have separate connection targets. The Identity job accepts an empty schema or matching table/column names and migration history. It does not compare every constraint or type. Legacy EnsureCreated tables, partial initialization or unknown history require investigation on an isolated copy. Never reset a persistent volume or invent migration history. The guard targets the current initial version. Add and test an explicit upgrade path before adding subsequent Identity migrations.

The runtime role cannot create schemas or assign roles. The [grants](../../deploy/grants.sql) allow operational data access, Identity reads and user updates for authentication. Web and Worker share the runtime role. Separate per-service roles are a further hardening option. PostgreSQL initialization files run only on new storage. Changing a password in the environment file alone does not rotate an existing role.

## Create an individual account

On the trusted operator terminal, run the [setup helper](../../deploy/create-account.sh) once for each authorized user. Replace the example user ID and organization. The normal ordering role is Buyer. MaritimeAnalyst and PlatformOperator require explicit authorization. Organization identifiers determine which records an analyst may access. Use exactly one named role.

```bash
bash deploy/create-account.sh "$DV_ENV" example-user example-organization Buyer
```

The helper prompts twice without echo and passes the password over standard input. Supply at least 15 characters including uppercase, lowercase, a digit and punctuation. Passwords never belong in command arguments. Identity validates the password and stores its hash. Creation and assignment are transactional. Duplicate names fail without changing existing permissions. The user signs in at `/account/login` with that ID and password. Sign-in retrieves the persisted organization and role. Public registration and fixture seeding are disabled. Running migrations creates no user accounts.

## Proxy and verification

Point DNS at the host and restrict administrative access. Only the proxy publishes TCP ports 80 and 443. Review the [Caddyfile](../../deploy/Caddyfile) before enabling the public endpoint. Caddy handles HTTP redirection and TLS. Web trusts the forwarded scheme from one configured peer and uses secure authentication and anti-forgery cookies. No live provider credentials are needed.

```bash
dv_compose run --rm --no-deps proxy caddy validate --config /etc/caddy/Caddyfile
dv_compose up -d proxy
```

Check the HTTP redirect, certificate, cookie flags, closed registration, wrong-password rejection and authenticated selection page. Verify /health/live and /health/ready plus an actual sign-in. Readiness covers the operational database and worker heartbeat. Verify the same account and order after recreation. Confirm external access to database and Web ports is blocked. A public release also requires access throttling review, tested backups, recovery and release rollback.

## Local verification and references

Run `python3 tests/check-deployment.py` with Docker Compose installed. It uses placeholders and never starts services. Run the [PostGIS integration profile](../testing/postgis-integration.md) for the disposable Identity test. The test creates a random schema on the guarded loopback test database and removes only that schema.

[ASP.NET Core proxy configuration](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0) · [Caddy automatic HTTPS](https://caddyserver.com/docs/automatic-https) · [Npgsql connection parameters](https://www.npgsql.org/doc/connection-string-parameters.html) · [EF Core schema initialization](https://learn.microsoft.com/en-us/ef/core/managing-schemas/ensure-created)
