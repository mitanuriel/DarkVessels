# 007 — Deployment delivery checklist

[Specification](specs.md) · [Plan](plan.md) · [Acceptance](../../verification/acceptance-catalogue.md#deployment--change-007) · [Evidence](../../../docs/thesis/logbook.md)

For each implementation task, write the failing scenario first, record the failure, implement the smallest change and rerun the test. Keep failed, skipped and unrun checks visible. Record the commit and environment for each pass.

## Readiness

- [x] Review Compose, Dockerfiles, CI, startup, migrations, tool versions and isolation. Document [findings and gaps](../../../docs/deployment/readiness.md).
- [x] Draft specification, plan, acceptance scenarios and backlog on the feature branch.
- [x] Confirm fresh storage and individual accounts through a private command with an explicit organization and role.

## Local preparation

- [x] DEP-02/03. Test clean, repeat and incompatible schemas, failed migration, disabled registration, sign-in and denied access. Implement explicit Identity maintenance and the approved account strategy.
- [x] DEP-04. Verify the static port contract, missing configuration, trusted peer and cookie policy. Prepare [production settings and runbook](../../../docs/deployment/production.md).
- [x] DEP-04. Verify the production containers on loopback with Caddy, a local certificate and a disposable PostgreSQL 17 volume. Repeat after recreating all containers. See [local verification](../../../docs/thesis/logbook.md#production-compose-rehearsal).
- [ ] DEP-04. Verify public DNS, firewall, external port exposure and public TLS on the target network.
- [x] DEP-01/06. Prepare [manual delivery, provisioning, encrypted backup, restore and rollback](../../../docs/deployment/release.md). Pass offline gateway failure tests and isolated database and key recovery. See [local evidence and limitations](../../../docs/thesis/logbook.md#release-and-recovery-rehearsal).
- [ ] DEP-01/06. Complete restricted SSH, missing remote image and two-release rollback checks on the approved host. Publication and saved-result preservation are recorded below.
- [x] DEP-01–07. Complete the [isolated rehearsal](../../../docs/deployment/rehearsal.md) with PostgreSQL 17. [Evidence and decision](../../../docs/thesis/logbook.md#clean-vm-delivery-and-recovery) cover the clean VM, Chromium order, service failures, restart, repeated migrations and encrypted restoration. Proceed to host preparation only.
- [ ] Verify recovery after a database interruption on the target, including an actual new selection after Web and Worker restart. Verify external map assets and the alternative input. Keep public release pending remote checks.

## Deployment verification

- [ ] Confirm capacity, budget and owner approval. Provision, harden and record the host configuration.
- [ ] Deploy approved digests, migrate, verify domain, TLS, access and the complete fixture journey.
- [ ] Rehearse recovery and remote stop/start. Verify all seven criteria and record gaps before freezing functionality.
- [ ] DEP-07. Review redacted verification records against the release.

## Unified delivery

- [x] DEP-01/04/06. Combine publication and optional deployment, preserve the two permission boundaries and test fail-closed delivery and IP-only TLS.
- [x] Verify private publication and promotion on the approved main revision. [Manual delivery and separate private upgrade](../../../docs/thesis/logbook.md#private-fixture-upgrade).
- [x] DEP-01. Remove typed revision input and test stale dispatch rejection, explicit deployment and backup checks [locally](../../../docs/thesis/logbook.md#manual-delivery-from-main).
- [x] Run delivery with the defaults after promotion to main. Verify that the published manifest matches the dispatch.

## Automatic main deployment

- [x] Verify automatic publication and healthy private fixture deployment after main CI. [First run](https://github.com/mitanuriel/DarkVessels/actions/runs/50973236169) at `060aa06` and [repeat](https://github.com/mitanuriel/DarkVessels/actions/runs/51387080170) at `6a7400a` passed. See [release evidence and limits](../../../docs/thesis/logbook.md#private-automatic-upgrades).

- [x] DEP-01/04/06. Test trusted triggers, archive verification, stale main, failed backup and per-attempt health confirmation. See [evidence](../../../docs/thesis/logbook.md#automatic-main-deployment).
- [ ] Check original order continuity and registry cleanup against the first automatic upgrade separately from the workflow status.
- [ ] Test cross-release recovery separately. A changed PostgreSQL image digest prevents one-command rollback.

## Registry job credentials

27 December 2026 · DEP-01 · QR-06/13/16 · develop `ff6c52c`

- [x] Replace the publisher's file-backed Docker login with a registry-specific helper. Use the existing job identity only for ghcr.io. Keep authentication data out of Docker configuration, logs and release artifacts. Preserve private image and digest checks.
- [x] Verify push and Buildx lookup with synthetic credentials, rejection of other hosts and operations, missing credentials, and cleanup after success and failure. Run the existing release safeguards offline. [Local results and limitations](../../../docs/thesis/logbook.md#ghcr-publisher-verification) cover the failing baseline, four simulated pushes and all 577 default tests.
- [ ] On the next owner-approved main release, confirm private publication without a Docker storage warning and verify the deployment receipt.
