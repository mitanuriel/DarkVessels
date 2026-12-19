# 007 — Deployment delivery checklist

[Specification](specs.md) · [Plan](plan.md) · [Acceptance](../../verification/acceptance-catalogue.md#exam-deployment--change-007) · [Evidence](../../../docs/thesis/logbook.md)

For each implementation task, write the failing scenario first, record the failure, implement the smallest change and rerun the test. Keep failed, skipped and unrun checks visible. Record the commit and environment for each pass.

## 19 December 2026 · Readiness

- [x] Review Compose, Dockerfiles, CI, startup, migrations, tool versions and isolation. Document [findings and gaps](../../../docs/deployment/readiness.md).
- [x] Draft specification, plan, acceptance scenarios and backlog on the feature branch.
- [ ] Review open decisions with the owner before changing runtime behavior.

The Identity model test failed before the initial migration was scaffolded. Both predate this change document. A local repeat-migration probe passed. The draft does not wire production initialization. See the logbook for database version limits.

## 20–22 December · Local preparation

- [ ] 20 Dec · DEP-02/03. Test clean, repeat and incompatible schemas, failed migration, disabled registration, sign-in and denied access. Implement explicit Identity maintenance and the approved account strategy.
- [ ] 20 Dec · DEP-04. Test missing configuration, public port exposure and proxy trust. Prepare isolated production Compose settings, placeholders and TLS configuration.
- [ ] 21 Dec · DEP-01/06. Test failed gates and unavailable images. Prepare approved image delivery, provisioning instructions, backup, restore and rollback procedures.
- [ ] 22 Dec · DEP-01–07. Rehearse on isolated storage with PostgreSQL 17. Test worker loss, database failure, restart, browser flow and restore. Capture evidence and decide whether to proceed.

## 23–29 December · VM and report

- [ ] 23 Dec · Confirm capacity, budget and owner approval. Provision, harden and record the host configuration.
- [ ] 24–25 Dec · Deploy approved digests, migrate, verify domain, TLS, access and the complete fixture journey.
- [ ] 26–27 Dec · Rehearse recovery and remote stop/start. Verify all seven criteria and record gaps before freezing functionality.
- [ ] 28–29 Dec · Redact evidence, review the report and target submission. Preserve the holiday break. Use 3–5 January only as contingency.

## January 2027 · Exam

- [ ] Rehearse the architecture and demo. Check the release and backup on 20 January. Demonstrate on 21 January.
- [ ] After owner confirmation, archive, remove paid resources and verify billing. Target 22 January.
