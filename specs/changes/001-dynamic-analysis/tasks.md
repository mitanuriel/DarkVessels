# 001 · Delivery tasks

[Specification](specs.md) · [Plan](plan.md) · Passive fixture checks integrated

## Review boundary

The owner authorised the standalone passive workflow and implementation PR. The owner selected automatic execution alongside CI with optional manual dispatch. DA-T9 supersedes the original two-probe scope and advisory policy. Retain offline analysis and seven-day maximum retention. Hosted results appear under DA-T9 and DA-T10 below. Active testing remains deferred.

## Implementation checks

Follow the [delivery routine](../../../docs/requirements/delivery-routine.md). For each slice, first record a failing assertion for the intended reason, then implement the minimum and rerun. Use independently authored synthetic examples. Keep all tasks below open until the corresponding evidence exists.

- [ ] **DA-T1 · DA-01** Check workflow structure and permissions offline. Reject additional events, arbitrary inputs, unpinned tools, write permissions, secrets and shared concurrency. Check the DA-01 event table against CI. Cover pull_request opening, reopening and updates for both base branches, push to main, and workflow_dispatch on develop. Reject other PR bases, tag pushes and other dispatch refs. Verify a feature push updating a PR yields one run and a develop push yields no push run. Compare existing workflow files and required checks with the baseline.
- [ ] **DA-T2 · DA-02, DA-03** Compare expected probe results with [contract tests](../../../tests/DarkVessels.Web.IntegrationTests/Operations/OperationalHealthContractTests.cs) and [endpoint tests](../../../tests/DarkVessels.Web.IntegrationTests/Operations/HealthEndpointTests.cs). Test invalid fixture configuration, egress, failed migration, stale heartbeat, recovery on the last allowed attempt, deadline expiry and invalid JSON. Verify zero captures on rejection. Confirm the isolated stack on a disposable Linux runner.
- [ ] **DA-T3 · DA-04** Test exact exchange counts with a stub transport. Reject duplicates, missing entries, wrong origin, method, query, path and redirects before any follow-up. Prove passive processing offline using synthetic HAR controls with independently expected rule results. Simulate empty input and a queue timeout. Require two processed messages for the real fixture.
- [ ] **DA-T4 · DA-05, DA-06** Test zero and nonzero alerts, invalid reports, upload failure, cancellation and cleanup failure. Put dummy markers in headers, cookies, bodies, alert text and errors. Assert no marker reaches logs, summaries or artifacts. Inspect retention and project resource removal. Never treat a skipped check as passing.
- [ ] **DA-T5 · DA-01 through DA-06** Record an automatic implementation PR run, then a main push and a manual develop run after the owner-led release. Capture event, tested SHA, tool pins, coverage, outcomes, timings, artifact expiry and alert decisions. Link safe evidence in the [logbook](../../../docs/thesis/logbook.md) and [evidence index](../../../docs/thesis/evidence-index.md). Review whether to continue the pilot. Leave existing gates intact.

## Future delivery and deployment work

- [ ] **DA-T6 · DA-07** Agree the Hetzner domain and expected public IP after provisioning. Specify synthetic cases for valid HTTPS, expired or mismatched certificates, unexpected address, off-site redirect and unavailable server. Review public page coverage beyond health probes.
- [ ] **DA-T7 · DA-08** Review the isolated active assessment scope, synthetic identities, permission record, stop and recovery criteria. Verify that missing approval or a production target prevents assessment. Keep the automatic fixture pilot independent.
- [ ] **DA-T8 · DA-09** Check the proposed release decision table against failed deployment, powered-down host, stale evidence, skipped assessment, incomplete analysis and confirmed findings. Agree promotion and exception ownership before changing gates.

## Proposal verification

Base develop at `6924e68e027a6ffe8c832bd63d9e5016c16340fa`. AI drafted the design. Reviewed the proposed sequence against CI, Compose, the operational contract and the change convention. The base Compose egress network requires the isolation check in DA-T2. Passed `git diff --cached --check` and a local Python check of 30 relative links in the proposal, index and logbook introduction, index date, six criterion IDs, five task IDs and both health paths against CI and OpenAPI.

The roadmap revision extends the same documentation checks to nine criteria and eight tasks. The automatic trigger revision checks the DA-01 event table against the existing CI filters and removes obsolete trigger restrictions. No executable changes. Build, application tests, Compose startup, ZAP, GitHub Actions and artifact handling were not run. Linux network behaviour and passive import coverage remain open verification items.

## Automatic passive workflow verification

18 December 2026 · DA-T1 through DA-T5 · Implementation on top of `a36f157`

The first run of `python3 -B scripts/dynamic-analysis/test_fixture.py` failed with the helper absent. A malformed report then exposed a missing version check. All nine offline tests passed after implementation. Checked the trigger block against CI and used independent synthetic responses for health, scope, redaction and missing-control cases. Bash syntax, YAML parsing, merged Compose JSON policy validation and whitespace checks passed. Docker Desktop was offline. Local tests do not establish hosted isolation, ZAP coverage, artifact expiry, cancellation or release event behaviour. Future deployment and active assessment remain out of scope.

PR #76 · [Hosted run 50304112098](https://github.com/mitanuriel/DarkVessels/actions/runs/50304112098) at `7d15638` passed in 2m49s with Web namespace loopback. ZAP 2.17.1 processed two fixture responses. Rule 10021 flagged the missing X-Content-Type-Options header on liveness at low risk. Readiness had no reported alert. Cleanup passed. Artifact 17229853614 contained only the sanitised JSON summary with a seven-day expiry. This is passive fixture evidence only.

Sonar reported 0% new coverage because the initial tests lived outside its discovery directory. Moved them to `tests/python/test_dynamic_analysis.py` and added independent positive and rejection cases. The focused run passed 13 tests. With coverage 7.13.4, `python -B -m coverage run --branch -m unittest discover -s tests/python` passed 23 tests and measured 95% for the helper. No threshold or exclusions changed. Recheck hosted results at the PR head.


## DA-T9 · DA-10 and DA-11 · Passive pages and API regressions

- [x] Prove the old two-response collector misses the required coverage. Test wrong content, unsafe API responses, form regressions, high findings and publication order.
- [x] Extend the existing offline job. Verify five imports, cleanup, sanitised counts and review status on the PR.

23 December 2026 · Base `92cdbb2`. Original focused suite passed 13 tests. Revised tests failed on the two-message collector, import count and missing response and gate checks. After implementation, `python3 -B tests/python/test_dynamic_analysis.py` passed 14 tests and `python3 -B -m unittest discover -s tests/python` passed 24. Synthetic high findings blocked, low findings required review and zero findings passed. Bash syntax and whitespace checks passed. Hosted runtime, artifact and Sonar results belong in the PR. No live or authenticated checks.

[PR 103](https://github.com/mitanuriel/DarkVessels/pull/103) and [manual dispatch](https://github.com/mitanuriel/DarkVessels/actions/runs/51338812874) at `aa9013b` confirmed five responses, cleanup and one sanitised summary. Both reported four medium, four low, five informational and zero high instances.

## DA-T10 · DA-12

- [x] Demonstrate missing headers, implement the response policy and run offline regression tests.
- [x] Compare the unchanged passive workflow with the DA-T9 baseline and record remaining findings in the PR.

23 December 2026 · At `aa9013b` all eight ResponseHeaderTests failed before implementation and passed afterwards. SDK 10.0.402 restore, format verification, Release build with warnings as errors and default offline tests passed (100 Domain, 301 Infrastructure and 176 Web). PostGIS verification and passive analysis run in CI. External assets, live providers and deployment were not exercised locally.

23 December 2026 · [PR #104](https://github.com/mitanuriel/DarkVessels/pull/104) compared the [DA-T9 baseline](https://github.com/mitanuriel/DarkVessels/actions/runs/51338812874) with the [header fix](https://github.com/mitanuriel/DarkVessels/actions/runs/51339987292). Both used the same ZAP 2.17.1 image and five responses. High remained zero. Medium and low each fell from four to zero. Four informational instances remained across login and registration (10109 and 10112). The outcome remained `review`.

[Browser verification](../../../docs/thesis/logbook.md#23-december-2026--browser-verification-of-da-12) on `4b7dd45` confirmed CSP compatibility for the public map, account forms and interactive selection map with local assets and simulated tiles.
