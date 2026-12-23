# 001 · Implementation plan

[Specification](specs.md) · [Tasks](tasks.md) · Phase 1 in review

## Phase 1 · Invocation and trust

[Dynamic Analysis](../../../.github/workflows/dynamic-analysis.yml) runs [the fixture script](../../../scripts/dynamic-analysis/run.sh) with a [Compose override](../../../scripts/dynamic-analysis/compose.yml) and [offline plan](../../../scripts/dynamic-analysis/plan.yaml). Match the [GitHub Actions event rules](https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows) used by CI. Filter `pull_request` by base branch (`develop` or `main`) with the default opened, reopened and synchronize activities. Filter `push` to `main` alone. Apply the `refs/heads/develop` guard only to `workflow_dispatch`, with no inputs. Run alongside CI without a completion trigger.

Use a fresh GitHub-hosted Ubuntu runner and a 25-minute job limit. Treat PR code as untrusted. Preserve GitHub fork approval controls and exclude `pull_request_target`. Record the PR merge SHA as the tested revision on PRs and the event commit on pushes and dispatches. Check out the event SHA with persisted credentials disabled. Use only `contents: read`, no environment or user secrets, no token passed to containers, and no privileged scanner or Docker socket mount. Pin reviewed actions to full commit SHAs and ZAP to a reviewed image digest. Record the scanner version and rule set. Fetch build dependencies and images before runtime isolation.

Use a Dynamic Analysis concurrency group keyed by event and PR number or ref. Cancel superseded PR runs within that group only. Do not call or edit [CI](../../../.github/workflows/ci.yml) or [Sonar](../../../.github/workflows/sonarqube-cloud.yml), consume their artifacts or cancel their jobs. Follow GitHub’s [secure use guidance](https://docs.github.com/en/actions/reference/security/secure-use).

## Fixture lifecycle

Reuse the Containerize sequence from CI and [Compose services](../../../compose.yml) with a unique project per run and attempt. Use the checked-in `.env.example` placeholders for disposable PostGIS and seeded fixture identities only. Start from empty volumes, with no imported orders, user records or provider payloads. Keep the [fixture contract](../../verification/fixture-contract.md). Never sign in or queue work.

1. Use `docker compose --env-file .env.example` with that project and the CI-only override for every step. The base file connects Web and Worker to an egress network. Make that network internal too, keep data internal, and remove all port publications. Check effective settings without printing them. Require `SourcePolicy__Mode=Fixture` and `SourcePolicy__LiveEnabled=false` on both services. Verify isolation and loopback reachability on Linux before accepting the design. Use a read-only Python collector sharing only the Web network namespace, with no capabilities or inherited Web credentials. Keep ZAP itself offline.
2. Validate with `--profile maintenance config --quiet`, then `--profile maintenance build postgis web worker migrator`. Start `up -d --wait --wait-timeout 120 postgis`, require `--profile maintenance run --rm migrator` to succeed, then `up -d --no-build web worker`. Check all three long-running services.
3. Poll `http://127.0.0.1:8080/health/live`, then `/health/ready` on the same origin. Allow 30 attempts per probe, two seconds between attempts, three seconds per request and a 90-second wall limit per probe. Bypass proxies and disable redirects. Retry connection startup failures and readiness 503 only. Validate 200 JSON against the [health contract](../../contracts/operational-health.openapi.json), including empty live components and healthy database and worker for ready. Recheck both during capture.
4. Reserve time for unconditional cleanup. Run `--profile maintenance down -v --remove-orphans` on this project only, remove transient analysis files and verify removal. On forced termination the ephemeral runner is the final isolation boundary. Record unverified cleanup as unknown.

## Passive processing

Capture five fresh request/response pairs from the running Web service into a temporary HTTP Archive (HAR). Use fixed literals for origin and paths, no credentials, cookie store, query, redirects or link traversal. Validate the entire archive against DA-04 before import. Keep it private to the runner. This separates network access from analysis and makes the exact coverage count testable.

Run a non-root ZAP container without networking, updates or shared state. Mount only read-only inputs and a private temporary output directory. Use the Automation Framework [HAR import](https://www.zaproxy.org/docs/desktop/addons/import-export/automation/), [passive scanner](https://www.zaproxy.org/docs/desktop/start/features/pscan/) and [passiveScan-wait](https://www.zaproxy.org/docs/desktop/addons/passive-scanner/job-pscanwait/) with a two-minute queue limit and five-minute process limit. No URL import, spider or active jobs. Require proof that all five messages entered passive processing, enabled rules ran and the queue drained. Validate this with a known synthetic warning and a clean control before rollout. The job first analyses a separate synthetic archive in a fresh container. Rule 10036 must flag the version-bearing Server header on the first control response and stay absent on the second. Both archives require five imported messages and a completed passive wait. The pinned image digest identifies the bundled rules. If the pinned version cannot supply that evidence, block the pilot.

For DA-10 retain the 4 KiB JSON limit. Limit each HTML response to 64 KiB, verify its media type and page identity and inspect form markup offline. Keep transient server cookies and tokens only in private inputs and raw output until cleanup. Use three synthetic HTML controls alongside the two independent JSON controls. For DA-11 evaluate the summary after upload so a blocking result remains reviewable.

## Output and rollout

Build a new allowlisted JSON summary from validated results. Include only event type, tested SHA, run ID and attempt, pinned tool and ruleset identifiers, fixed route labels, coverage counts, numeric rule IDs, risk enums, counts and outcome. Reject invalid types and unknown labels. Discard evidence strings, URLs, headers, cookies, tokens, bodies, local paths and stack traces. Suppress raw stdout and stderr including Compose diagnostics. Keep raw HAR, logs and scanner reports out of Git, caches, artifacts and job summaries.

Upload only the checked summary under a unique run/attempt name using [workflow artifacts](https://docs.github.com/en/actions/how-tos/writing-workflows/choosing-what-your-workflow-does/storing-and-sharing-data-from-a-workflow) with seven-day retention or the lower repository maximum. Assume anyone with repository read access can see it. Print only validated totals or fixed failure codes. Treat tool errors, unexpected warnings, timeouts, missing evidence, publication errors and failed cleanup as job failures. Distinguish rule alerts from tool failures. A maintainer reviews alerts by rule and probe before recording a disposition.

GitHub requires the workflow on the default branch for [manual dispatch](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow). Here that is `main`. After approval, validate locally first. Verify automatic execution on the implementation PR. After the normal owner-led release, verify the main push and optional dispatch against develop. Review these three complete pilot runs for coverage, false positives, duration and data exposure. DA-11 replaces the pilot advisory policy for high findings. Keep branch protection unchanged. Suspend the workflow on scope or disclosure concerns.

## Future pipeline integration

Keep deployment checks separate from the automatic fixture pilot. For DA-07 and DA-09, propose a separate deployment verification workflow requested by the delivery pipeline only after a successful, ready Hetzner deployment. Bind evidence to the release manifest. Validate the approved domain, public IP and HTTPS identity against controlled environment configuration. Leave actual addresses unset until provisioning. The deployment check may review normal public responses passively. Report certificate validation separately from ZAP findings. Never let a manual branch selection or free-form URL redirect the pilot to a server.

For DA-08, reserve a separate pre-promotion review for an isolated HTTPS deployment of the candidate image. [ZAP describes active scanning](https://www.zaproxy.org/docs/desktop/start/features/ascan/) as an attack on the selected target. Require explicit permission, disposable synthetic state, a named reviewer and recovery evidence. Keep it outside routine production verification. No active payloads or attack procedures are specified here.

The proposed order is candidate build, isolated assessment review, approved promotion, Hetzner deployment, readiness, then HTTPS verification. Keep each result independently visible. A redeployment invalidates prior deployment evidence.


## DA-12 · Browser response policy

Set nosniff before static files and endpoints. Apply DENY and an enforcing CSP when HTML responses start, replacing the antiforgery fallback frame header. Restrict Leaflet scripts and styles to the existing versioned file URLs and allow tile images only as images. Test actual HTTP headers through WebApplicationFactory and recheck all five routes in the unchanged offline workflow. Neither test establishes browser rendering or the deployed proxy configuration.
