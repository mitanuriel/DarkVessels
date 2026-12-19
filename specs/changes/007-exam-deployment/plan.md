# 007 — Deployment plan

[Specification](specs.md) · [Tasks](tasks.md) · [Readiness review](../../../docs/deployment/readiness.md) · [Acceptance scenarios](../../verification/acceptance-catalogue.md#exam-deployment--change-007)

## Delivery boundary

Extend [DEV-11](../../active/tasks.md) and [the technical plan](../../active/plan.md). This draft proposes implementation choices for owner review. Keep deployment settings separate from local fixture defaults. Do not change public authentication, provision secrets or deploy as part of the review. The owner controls the release to main.

## Proposed implementation

1. **AC1** · Use the [existing CI checks](../../../.github/workflows/ci.yml) and test the exact linux/amd64 release images. Publish Web, Worker, Migrator and the PostgreSQL 17/PostGIS 3.6 wrapper by immutable digest. Record commit, digests and previous release. Require explicit release approval. Recheck x86 stock and the 176 DKK monthly budget including VAT, IPv4, backup and domain before ordering.
2. **AC2–3** · Keep the operational Migrator. Add a separate one-shot Identity migration step with its own connection and history. Validate the existing schema before changes. A legacy EnsureCreated database requires a reviewed upgrade on a restored copy. Do not infer adoption from table names. Keep the fixture seeder and registration off in the deployed profile. Decide how to issue individual exam accounts, separate runtime from migration permissions and verify authorization before public use.
3. **AC4** · Route the domain through a host reverse proxy such as Caddy to loopback Web. Trust forwarded scheme only from the verified proxy peer. Restrict SSH, redirect HTTP and verify TLS and cookies. Supply secrets at runtime and protect persistent Data Protection keys. Review logs and screenshots for accidental disclosure.
4. **AC5** · Start private PostGIS, run both maintenance steps, then start Web and Worker. Test /health/live and /health/ready and separately verify Identity login. Check a fixture order through to a saved result. Monitor CPU, memory, disk, response times and heartbeat. Rehearse container recreation locally and full stop/start remotely.
5. **AC6–7** · Before schema changes, capture encrypted off-host backups of both databases, required roles and protected keys. Restore on isolated storage and compare the fixture order and user access. On a failed release stop writes and revert image digests only when schema-compatible. Otherwise restore a matched release and data set after owner review of possible data loss. Record elapsed time, operator and redacted results.

## Open decisions

Confirm the hostname, exam account process, off-host destination, retention period and recovery objectives. Recheck VM availability and cost on 23 December. A separate live-provider approval and test plan are needed for live data. The [runtime guide](../../../docs/architecture/containerized-runtime.md) and [PostGIS runbook](../../../docs/testing/postgis-integration.md) remain the sources for current local procedures.
