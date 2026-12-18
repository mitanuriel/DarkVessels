# 001 · Passive dynamic analysis with OWASP ZAP

Created: 2026-12-18

**Proposed for review · P1 quality improvement** · [Plan](plan.md) · [Tasks](tasks.md)

A maintainer needs a repeatable way to inspect the HTTP responses of a running DarkVessels fixture and distinguish a passive alert from an incomplete check. The first release covers only the two anonymous operational probes. A clean run says nothing about authenticated pages, access control, browser behaviour, provider integration or deployment security.

## Acceptance criteria

| ID | Given and when | Required observation |
| --- | --- | --- |
| DA-01 | A maintainer manually selects the approved develop ref for Dynamic Analysis | A standalone GitHub Actions run records the selected SHA. It needs only read access to repository contents. No target input, repository secrets, issue creation or PR comments. Other refs stop before checkout. Pushes and PRs do not trigger it. Existing CI, Sonar and merge rules stay unchanged. |
| DA-02 | The job prepares a fresh fixture stack | Only synthetic local data and disposable volumes are present. Both application processes select Fixture with live access disabled. Missing configuration, a non-local binding or unverified network isolation stops collection. No real credentials or persistent data are used. |
| DA-03 | Web starts while the worker heartbeat is missing | Liveness alone cannot start collection. Readiness 503 may recover within the [plan](plan.md) deadline. Require both probes to return contract-valid 200 responses with healthy database and worker. Expiry or malformed success fails without invoking ZAP. |
| DA-04 | The stack is ready | Collect one fresh anonymous GET response per approved path. Reject redirects, extra entries, query strings, unexpected methods, origins or paths. No follow-up request to a rejected destination. ZAP processes both saved exchanges passively with networking disabled. Missing coverage or unfinished processing fails even with zero alerts. |
| DA-05 | A complete run has zero alerts or one or more alerts | Publish a sanitised summary for seven days at most. Show counts by risk and rule for each probe, including explicit zero totals. During the pilot, flag findings for review without failing on severity. A missing, unsafe or unpublishable report fails the run. |
| DA-06 | Setup, collection, analysis or publishing fails, or the run is cancelled | Preserve failure or cancellation, never report a clean result. Show only a fixed safe stage and reason where possible. Attempt cleanup on every exit. Verify no project containers, networks, volumes or raw files remain on normal or handled exits. |

No active scanning, attack reproduction, exploit development, spidering, form submission, login or discovery. No staging, production, live Copernicus, map tiles or external analysis targets. No change to HTTP contracts, application behaviour or the existing quality gate.

## Traceability

Follow the [active requirements](../../active/specs.md), [matrix](../../../docs/testing/traceability.md) and [acceptance catalogue](../../verification/acceptance-catalogue.md). DA identifiers are local to this proposal.

| Existing basis | Proposed criteria | Verification work |
| --- | --- | --- |
| QR-16, CI-01 in the [active backlog](../../active/tasks.md) | DA-01 | DA-T1 workflow policy |
| QR-03, QR-06, US-09 AC3, FR-16, AT-OPS-03 | DA-02, DA-03 | DA-T2 fixture and health tests |
| QR-03, QR-07, QA-API-01 | DA-04 | DA-T3 capture and passive processing tests |
| QR-06, QR-07, QR-16 | DA-05, DA-06 | DA-T4 evidence and failure tests, DA-T5 pilot review |
