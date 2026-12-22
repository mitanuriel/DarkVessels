# 007 — Deployment plan

[Specification](specs.md) · [Tasks](tasks.md) · [Readiness review](../../../docs/deployment/readiness.md) · [Acceptance scenarios](../../verification/acceptance-catalogue.md#deployment--change-007)

## Delivery boundary

Extend [DEV-11](../../active/tasks.md) and [the technical plan](../../active/plan.md). Keep deployment settings separate from local fixture defaults. Use the existing release process for main.

## Proposed implementation

1. **AC1** · Use the [existing CI checks](../../../.github/workflows/ci.yml) and test the exact linux/amd64 release images. Publish Web, Worker, Migrator and the PostgreSQL 17/PostGIS 3.6 wrapper by immutable digest. Record commit, digests and previous release. Owner promotion to main authorizes the automatic fixture upgrade. Recheck x86 stock and the approved monthly budget including VAT, IPv4, backup and domain before ordering.
2. **AC2–3** · Keep the operational Migrator. Add a separate one-shot Identity migration step with its own connection and history. Validate the existing schema before changes. A legacy EnsureCreated database requires a reviewed upgrade on a restored copy. Do not infer adoption from table names. Keep the fixture seeder and registration off in the deployed profile. Start on fresh storage without importing local accounts. Provision each account with a private maintenance command, explicit organization and one named platform role. Read the password from standard input. Sign in through the existing website using the stored Identity hash and claims. Separate runtime from migration permissions and verify authorization before public use.
3. **AC4** · Route the domain through Caddy on a dedicated Compose edge network to the unpublished Web port. Trust forwarded scheme only from the verified proxy peer. Restrict SSH, redirect HTTP and verify TLS and cookies. Supply secrets at runtime and protect persistent Data Protection keys. Review logs and screenshots for accidental disclosure.
4. **AC5** · Start private PostGIS, run both maintenance steps, then start Web and Worker. Test /health/live and /health/ready and separately verify Identity login. Check a fixture order through to a saved result. Monitor CPU, memory, disk, response times and heartbeat. Rehearse container recreation locally and full stop/start remotely.
5. **AC6–7** · Before schema changes, capture encrypted off-host backups of both databases, required roles and protected keys. Restore on isolated storage and compare the fixture order and user access. On a failed release stop writes and revert image digests only when schema-compatible. Otherwise restore a matched release and data set after owner review of possible data loss. Record elapsed time, operator and redacted results.

## Automatic delivery and deployment

Successful main CI triggers CD. Require the exact trusted source run and recheck all six checks before publication and deployment. Use a dedicated registry job and a production job that waits for a verified status from the private Mac service. Keep SSH keys and decryption on the Mac. Require fresh backup evidence for each update. Report missing confirmation as failure. See the [operator runbook](../../../docs/deployment/release.md) for time limits, manual recovery and prerequisites.

Public DNS, external HTTPS, retention policy and recovery time remain separate decisions. Require separate approval for live providers or additional infrastructure.
