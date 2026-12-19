# 007 — Deployment delivery checklist

[Specification](specs.md) · [Plan](plan.md) · [Acceptance](../../verification/acceptance-catalogue.md#deployment--change-007) · [Evidence](../../../docs/thesis/logbook.md)

For each implementation task, write the failing scenario first, record the failure, implement the smallest change and rerun the test. Keep failed, skipped and unrun checks visible. Record the commit and environment for each pass.

## Readiness

- [x] Review Compose, Dockerfiles, CI, startup, migrations, tool versions and isolation. Document [findings and gaps](../../../docs/deployment/readiness.md).
- [x] Draft specification, plan, acceptance scenarios and backlog on the feature branch.
- [ ] Review open decisions with the owner before changing runtime behavior.

## Local preparation

- [ ] DEP-02/03. Test clean, repeat and incompatible schemas, failed migration, disabled registration, sign-in and denied access. Implement explicit Identity maintenance and the approved account strategy.
- [ ] DEP-04. Test missing configuration, public port exposure and proxy trust. Prepare isolated production Compose settings, placeholders and TLS configuration.
- [ ] DEP-01/06. Test failed gates and unavailable images. Prepare approved image delivery, provisioning instructions, backup, restore and rollback procedures.
- [ ] DEP-01–07. Rehearse on isolated storage with PostgreSQL 17. Test worker loss, database failure, restart, browser flow and restore. Capture evidence and decide whether to proceed.

## Deployment verification

- [ ] Confirm capacity, budget and owner approval. Provision, harden and record the host configuration.
- [ ] Deploy approved digests, migrate, verify domain, TLS, access and the complete fixture journey.
- [ ] Rehearse recovery and remote stop/start. Verify all seven criteria and record gaps before freezing functionality.
- [ ] DEP-07. Review redacted verification records against the release.
