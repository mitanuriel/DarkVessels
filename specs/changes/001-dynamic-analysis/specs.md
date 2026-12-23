# 001 · Dynamic analysis with OWASP ZAP

Created: 2026-12-18

**Expanded passive checks · P1 quality improvement** · [Plan](plan.md) · [Tasks](tasks.md)

A maintainer needs a repeatable way to inspect the HTTP responses of a running DarkVessels fixture and distinguish a passive alert from an incomplete check. DA-10 extends the original two operational probes to five anonymous responses. A clean run says nothing about authenticated pages, access control, browser behaviour, provider integration or deployment security.

The roadmap extends the local demo to a Hetzner deployment with a real domain, public IP address and HTTPS. The planned continuous integration, delivery and deployment pipeline will need evidence tied to the deployed release. The pilot remains independently runnable. Future stages require their own approval and do not inherit permission from the pilot.

## Phase 1 · Automatic fixture analysis alongside CI

Dynamic Analysis runs independently on the same automatic events as Continuous Integration. It does not wait for CI to finish. Only the passive fixture checks run on these events. DA-11 governs job failure. Repository branch protection remains unchanged.

| Event | Expected behaviour |
| --- | --- |
| `pull_request` targeting `develop` or `main` | Run on opening, reopening and new commits to the PR. Test the proposed merge revision. |
| `push` to `main` | Run against the pushed revision. |
| Push to `develop`, a feature branch or a tag | No push run. Updating an eligible PR still triggers its PR run. |
| PR targeting another branch | No run. |
| `workflow_dispatch` | Allow an additional manual run on `develop` only. Reject other refs before checkout. |

Once the workflow is available on main, a maintainer with write access opens **Actions → Dynamic Analysis → Run workflow**, selects **develop** and confirms **Run workflow**. The selected Git commit identifies the code used to build a disposable copy on the runner. The choice of branch never selects a deployed host.

| ID | Given and when | Required observation |
| --- | --- | --- |
| DA-01 | An event matches the table above | Dynamic Analysis follows the event rules and records the trigger and tested SHA for each run. A feature push updating an eligible PR produces one PR run. The job needs only read access to repository contents. No target input, repository secrets, issue creation or PR comments. Existing CI, Sonar and merge rules stay unchanged. |
| DA-02 | The job prepares a fresh fixture stack | Only synthetic local data and disposable volumes are present. Both application processes select Fixture with live access disabled. Missing configuration, a non-local binding or unverified network isolation stops collection. No real credentials or persistent data are used. |
| DA-03 | Web starts while the worker heartbeat is missing | Liveness alone cannot start collection. Readiness 503 may recover within the [plan](plan.md) deadline. Require both probes to return contract-valid 200 responses with healthy database and worker. Expiry or malformed success fails without invoking ZAP. |
| DA-04 | The stack is ready | Collect one fresh anonymous GET response per approved path. Reject redirects, extra entries, query strings, unexpected methods, origins or paths. No follow-up request to a rejected destination. ZAP processes all five saved exchanges passively with networking disabled. Missing coverage or unfinished processing fails even with zero alerts. |
| DA-05 | A complete run has zero alerts or one or more alerts | Publish a sanitised summary for seven days at most. Show counts by risk and rule for each probe, including explicit zero totals. Apply DA-11 after publication. A missing, unsafe or unpublishable report fails the run. |
| DA-06 | Setup, collection, analysis or publishing fails, or the run is cancelled | Preserve failure or cancellation, never report a clean result. Show only a fixed safe stage and reason where possible. Attempt cleanup on every exit. Verify no project containers, networks, volumes or raw files remain on normal or handled exits. |

Pilot exclusions include active scanning, attack reproduction, exploit development, spidering, form submission, login or discovery. No staging, production, live Copernicus, map tiles or external analysis targets. No change to HTTP contracts, application behaviour or existing CI and Sonar gates.

## Passive expansion · 2026-12-23

**DA-10 (QR-07, AT-OPS-03)** After readiness, capture exactly one anonymous GET each for `/health/live`, `/health/ready`, `/`, `/account/login` and `/account/register`. The two JSON APIs must retain their exact safe schema and set no cookies. Require the home map and the correct account forms with a hidden antiforgery token, POST method and no-store caching. Fail on missing, oversized or substituted content. Never execute scripts, load assets, submit credentials or reuse cookies.

**DA-11 (QR-16)** Fail the passive job on incomplete evidence or a response regression. After publishing validated counts, fail on any high finding. A maintainer reviews every lower severity by rule and route in the PR and records follow-up. No automatic exceptions. A clean outcome covers only the five observed responses.

## Response hardening · 23 December 2026

**DA-12 (QR-07, QR-16)** Supersede the pilot exclusion on application changes only for defensive response headers. Prevent MIME sniffing on all five responses. Deny framing on the three HTML pages and enforce a content security policy restricting forms to this origin, disabling objects and base URL overrides, and preserving local scripts, styles, the existing pinned Leaflet assets and map images. No inline script or evaluation exemption. Preserve API bodies and account behaviour. Require regression tests and review fresh passive findings without exclusions.

## Production scanning decision

On 23 December 2026 the project retained passive analysis in CI. The collector reads five anonymous responses from a disposable fixture. ZAP analyses the saved exchanges offline. A deployed test copy can be disposable, whereas the shared Hetzner instance retains accounts, orders and queued work even in fixture mode. Modified requests could alter those records or disrupt service. Production is therefore outside the active testing scope.

This is a project risk decision. The [OWASP Developer Guide](https://devguide.owasp.org/en/06-verification/02-tools/01-dast/) explains the limits of automated coverage. [ZAP](https://www.zaproxy.org/getting-started/) warns that active tests can damage data or functionality. [GitLab](https://docs.gitlab.com/user/application_security/dast/browser/set_up_dast_tutorial/) advises using a test server because automated interactions can submit forms and change data. [NIST SP 800-115, executive summary](https://nvlpubs.nist.gov/nistpubs/legacy/sp/nistspecialpublication800-115.pdf#page=9) identifies testing a duplicate system as one way to manage risk. These sources support the choice without establishing a universal ban.

## Future acceptance criteria · Planned expansion

**DA-07 · Deployment verification.** After a successful Hetzner deployment and readiness confirmation, the delivery pipeline should request a separate HTTPS check for the approved release. Record the environment, deployed commit, image digest and deployment ID. Require the configured domain to match the approved deployment address and its certificate to be trusted, current and valid for that hostname. Verify HTTPS enforcement and review security headers on representative public pages using passive ZAP analysis. An unexpected address, invalid certificate, redirect outside scope or unavailable host yields no successful verification. Never substitute a raw IP for the hostname or disable certificate checks.

**DA-08 · Isolated active DAST remains a future improvement.** DarkVessels excludes active dynamic application security testing (DAST) from production, including the fixture-only Hetzner deployment. DA-08 is neither implemented nor a current release gate. A future assessment would require separate owner approval and a disposable, isolated HTTPS copy of the release candidate with synthetic data and test identities. Exclude production credentials, live integrations and third-party services. Document scope, monitoring, stop conditions, recovery and review before claiming any coverage. Without approval or verified isolation, leave the assessment unrun.

**DA-09 · Pipeline decisions.** Keep passive findings, failed checks and unassessed scope distinct in the release record. A failed deployment must never start a follow-up check. A powered-down server is unavailable, never a pass. Evidence from a different release cannot satisfy the current release. Define blocking thresholds and responsibility for exceptions before making any check mandatory. Until then, report results separately and preserve current CI gates.

## Traceability

Follow the [active requirements](../../active/specs.md), [matrix](../../../docs/testing/traceability.md) and [acceptance catalogue](../../verification/acceptance-catalogue.md). DA identifiers are local to this proposal.

| Existing basis | Proposed criteria | Verification work |
| --- | --- | --- |
| QR-16, CI-01 in the [active backlog](../../active/tasks.md) | DA-01 | DA-T1 workflow policy |
| QR-03, QR-06, US-09 AC3, FR-16, AT-OPS-03 | DA-02, DA-03 | DA-T2 fixture and health tests |
| QR-03, QR-07, QA-API-01 | DA-04 | DA-T3 capture and passive processing tests |
| QR-06, QR-07, QR-16 | DA-05, DA-06 | DA-T4 evidence and failure tests, DA-T5 pilot review |
| QR-13, DEV-11, QR-07 | DA-07 | DA-T6 deployment evidence |
| QR-03, QR-06, QR-12, QR-14 | DA-08 | DA-T7 assessment approval and coverage review |
| QR-07, QR-13, QR-16 | DA-09 | DA-T8 release decisions |
