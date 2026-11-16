# DarkVessels — Containerized Runtime Topology

**Status:** Implemented and locally/hosted-CI verified fixture foundation; Hetzner deployment remains pending\
**Scope:** `DEV-11A`, partial `DEV-11`, `CI-01`, `QR-13`, `QR-16`

## Decision

DarkVessels packages the long-running Web host, Worker, and PostGIS database as separate containers. Database migration is a fourth, short-lived maintenance image rather than a process embedded in Web or Worker startup.

```text
Browser -> 127.0.0.1:5055 -> Web
                               |  internal data network
                               v
                            PostGIS <- Worker
                               ^
                               |
                    one-shot Migrator (maintenance profile)

Web/Worker -> egress network (available for later explicitly enabled providers)
PostGIS    -> internal data network only
```

This separation keeps service responsibilities explicit:

- **Web** serves the Razor Pages fixture experience and health endpoints.
- **Worker** owns background processing and its durable heartbeat.
- **PostGIS** owns the operational and Identity databases on a persistent volume and publishes no host database port.
- **Migrator** applies the operational EF migration chain only when an operator invokes it explicitly. The guarded `--adopt-legacy-baseline` option is reserved for a reviewed legacy-database procedure after backup and planned downtime.

No container contains CDSE credentials or enables the live provider. Fixture mode remains the default. Native satellite products are not copied into an image or volume; the existing provider boundary limits any later approved Process API result to a server-side filtered, clipped 256×256 preview.

## Lightweight runtime and isolation controls

The root `Dockerfile` uses multi-stage builds. Compilation and restore happen in the pinned SDK image, while the final Web, Worker, and Migrator images contain only pinned chiseled .NET runtime layers plus their published output. Tests, source, documentation, local secrets, build output, Node dependencies, and data directories are excluded by `.dockerignore`.

The local image gate measured:

| Image | Observed local size | CI ceiling | Runtime user | SDK present |
| --- | ---: | ---: | --- | --- |
| Web | 83 MiB | 150 MiB | non-root `1654` | No |
| Worker | 55 MiB | 110 MiB | non-root `1654` | No |
| Migrator | 55 MiB | 110 MiB | non-root `1654` | No |

Web, Worker, and Migrator use a read-only root filesystem, drop all Linux capabilities, disable privilege escalation, bound `/tmp`, process count, CPU, memory, and JSON-log rotation, and disable .NET diagnostics in the runtime image. Web persists Data Protection keys in its own named volume so a container replacement does not invalidate an explicitly remembered fixture session. The operational and Identity PostgreSQL databases share the separate `postgis-data` volume, so accounts, selections, and orders survive ordinary Web/Worker/PostGIS container replacement and `docker compose down`. The local Compose slice does not encrypt those keys at rest; a deployed secret/key-management design remains part of `DEV-11`.

The database retains the upstream PostGIS runtime, adds only an initialization script that creates the separate Identity database on a fresh volume, and declares the upstream `postgres` account as its runtime user. Its data lives in a named volume, while access is limited to the internal Compose network. A fresh-volume smoke proves both databases initialize and become healthy under that non-root account. Web and Worker currently use the same local demonstration database role; least-privilege production roles remain deployment work.

## Shift-left verification

The independent `Containerize` CI job validates this deployment shape before merge:

1. resolve the Compose configuration with the documented non-secret example environment;
2. build the PostGIS, Web, Worker, and Migrator images;
3. reject application images that exceed the size budget, run as root, or contain a .NET SDK, and reject a root-configured PostGIS wrapper;
4. start a fresh isolated PostGIS volume;
5. run the explicit Migrator once;
6. start separate Web and Worker containers;
7. require successful `/health/live` and `/health/ready` responses; and
8. remove the disposable containers and volumes even after failure.

The local equivalent passed on 16 November 2026. The Migrator completed twice against the same disposable database, demonstrating idempotent repeat execution. Web, Worker, and PostGIS had distinct container IDs; restarting Web alone left Worker and PostGIS running, and readiness recovered as healthy. PR `#39` revision `b912426` then passed the hosted `Verify` and `Containerize` jobs, Sonar analysis, and the published SonarCloud quality gate. This is local and hosted-CI predeployment evidence, not a Hetzner result.

## Local fixture runbook

Copy the non-secret template, replace both demonstration passwords, then build and start a clean database:

```bash
cp .env.example .env
docker compose build postgis web worker migrator
docker compose up -d --wait postgis
docker compose --profile maintenance run --rm migrator
docker compose up -d web worker
curl --fail http://127.0.0.1:5055/health/live
curl --fail http://127.0.0.1:5055/health/ready
```

Stop the application without deleting its volumes:

```bash
docker compose down
```

Delete local demonstration volumes only when their data is intentionally disposable:

```bash
docker compose down -v
```

The `-v` form intentionally deletes stored local accounts, orders, and cookie keys. It must not be used for an ordinary restart when persistence is expected.

The legacy-baseline adoption flag must not be used as an ordinary startup command. It is allowed only after the database target, backup, downtime, and immutable schema fingerprint have been reviewed according to the operational migration evidence.

## Thesis-style decision paragraph (Danish)

Containeriseringen blev udformet efter et shift-left-princip, hvor driftsmæssige og sikkerhedsmæssige krav valideres allerede i pull request-fasen. Webapplikationen, worker-processen og PostGIS-databasen kører i adskilte containere, så de kan opdateres, genstartes og ressourcestyres uafhængigt, mens databaseændringer udføres af en eksplicit engangs-migrator. Multi-stage builds og chiseled .NET-runtime-images reducerede de målte applikationsimages til 83 MiB for Web og 55 MiB for både Worker og Migrator, uden SDK eller build-værktøjer i runtime-lagene. CI-pipelinen kontrollerer Compose-konfiguration, image-størrelse, non-root-bruger, fravær af SDK samt liveness og readiness mod en ny, isoleret database. Opdelingen reducerer dermed både angrebsfladen og koblingen mellem komponenterne og viderefører projektets datamæssige optimering: tunge native satellitprodukter placeres ikke i applikationscontainerne, og en senere aktiveret Copernicus-integration skal fortsat begrænses til serverfiltrerede og geografisk beskårne previews.

## Remaining deployment work

This slice deliberately does not claim:

- a registry-published image or immutable deployment digest;
- a Hetzner host, TLS/reverse proxy, firewall, DNS, or remote secret injection;
- database backup/restore, rollback, recovery-time, or persistent-volume migration evidence;
- encrypted Data Protection keys or separate least-privilege database roles;
- a deployed live Copernicus provider, native download, or Sentinel-2/cloud-filter path.

Those items remain the owner-present part of `DEV-11` and the later explicitly authorised live-provider work.
