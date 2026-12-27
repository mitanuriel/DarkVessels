# DarkVessels — Thesis Evidence Logbook

**Status:** Living factual record\
**Purpose:** Capture decisions, experiments, test outcomes, operational observations, and limitations while DarkVessels is planned and built. This logbook is raw evidence for the final thesis/report; it is not polished thesis prose.

**Related documents:** [product specification](../../specs/active/specs.md) · [technical plan](../../specs/active/plan.md) · [task backlog](../../specs/active/tasks.md) · [evidence index](evidence-index.md)

## 001 · Passive dynamic analysis proposal

18 December 2026 · [Review scope and verification](../../specs/changes/001-dynamic-analysis/tasks.md)

Reviewed the Containerize startup sequence, Compose network settings and anonymous health contract at develop `6924e68` for the AI-assisted proposal. The existing egress network needs isolation for this design. No CI change, application run or security assessment. Owner review remains open.

18 December 2026 · Expanded the proposal following owner feedback on the future Hetzner deployment. DA-07 through DA-09 separate post-deployment HTTPS verification from an independently approved active assessment of an isolated release candidate. No host was contacted or assessed.

18 December 2026 · The owner selected automatic fixture analysis alongside CI. DA-01 supersedes the earlier manual-only proposal at `882501f`. PRs targeting develop or main and pushes to main trigger independent passive checks. Manual develop runs remain available in the design. Compared the event table with the CI filters. No workflow was added or executed.

## SEC-ID-01

**17 December 2026 — Identity dependency maintenance (QR-16, QR-07)**

[PR #61, CI run #145](https://github.com/mitanuriel/DarkVessels/actions/runs/50111958564/job/154511018596) failed at `ddd4298` during the strict build. On unmodified `develop` at `99664cc`, an audited restore reproduced [NU1902](https://github.com/advisories/GHSA-47j5-f64q-w7xc) for Identity.EntityFrameworkCore and Identity.Core and [NU1903](https://github.com/advisories/GHSA-fq9x-gv3c-8fxr) for Identity.Core at 10.0.13.

Changing the Web reference to `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.16 resolved Identity.Stores and Identity.Core to 10.0.16 in Web integration tests. No audit suppression, application logic or schema change.

- `dotnet restore DarkVessels.sln --force --no-http-cache -p:NuGetAudit=true -p:NuGetAuditMode=all -warnaserror` against NuGet.org passed. `dotnet list DarkVessels.sln package --vulnerable --include-transitive --no-restore` reported no known vulnerable packages in all eight projects.
- `dotnet format DarkVessels.sln --verify-no-changes --no-restore`, Release build with `--warnaserror` (zero warnings or errors) and the CI operational migration snapshot check passed.
- `dotnet test` in Release with the CI default filter passed 99 Domain, 277 Infrastructure and 137 Web tests. The focused Web authentication and health filter passed 54 of those tests. No local Docker/PostGIS or live-provider run. Hosted checks remain separate evidence.

## How to use this logbook

Create an entry whenever a meaningful decision, test, integration result, CI/CD run, deployment, measurement, defect, or scope change occurs. Record facts while they are fresh.

### Evidence rules

1. Never invent a result, metric, test pass, deployment, or observation. Write `not yet measured`, `failed`, or `inconclusive` when that is the truth.
2. Separate the planned work from what was actually observed.
3. Link to safe evidence where possible: commit/PR, test report, CI run, redacted log, screenshot, Compose file, deployment checklist, or measurement data.
4. Do not copy credentials, tokens, real hostnames, personal data, or unredacted server configuration here.
5. Record failures, rejected options, and limitations. They are useful evidence for critical reflection.
6. If AI assisted a decision, test, or implementation, state what was independently verified. AI-generated text or code is not evidence until it is checked.

## Entry template

```md
## LOG-YYYY-MM-DD-XX — Short factual title

**Phase/task:** `TDD-02`\
**Specification trace:** `US-00`, `FR-18`, `QR-12`\
**Thesis theme:** Software quality / DevOps / deployment / performance / other\
**Environment:** Local / test / CI / Hetzner; relevant safe version identifiers\
**Question or hypothesis:** What were we trying to prove, decide, or investigate?

### Method or change

What was configured, tested, compared, or changed? Keep this factual and bounded.

### Evidence

- Commit/PR:
- Test report:
- CI run:
- Configuration/Compose reference:
- Screenshot/log/metric:
- Deployment verification:
- AI assistance and independent verification:

### Observed result

Facts only. State failures, missing data, or inconclusive results explicitly.

### Interpretation and limitation

What does the observation support? What does it *not* prove? What trade-off or limitation remains?

### Impact and next action

Which decision/task/evidence index entry changes next?
```

## Initial entries

## LOG-2026-11-02-01 — Thesis evidence system established

**Phase/task:** `THS-01`\
**Specification trace:** Revised assignment focus; `QR-07`, `QR-13`\
**Thesis theme:** Method, traceability, software quality, and DevOps evidence\
**Environment:** Project documentation only\
**Question or hypothesis:** How will evidence be retained while the mock/test platform is built rather than reconstructed from memory when writing the thesis?

### Method or change

Created this factual logbook and the associated evidence index. Updated the technical plan and task backlog so that relevant completed work requires an evidence entry.

### Evidence

- Technical plan: [plan.md](../../specs/active/plan.md)
- Task backlog: [tasks.md](../../specs/active/tasks.md)
- Evidence map: [evidence-index.md](evidence-index.md)
- AI assistance and independent verification: AI assisted the documentation structure; the structure was checked against the revised project problem statement and the validated project specification. No runtime claims were generated.

### Observed result

The documentation structure exists. No platform implementation, automated test result, CI run, deployment result, or performance measurement is claimed by this entry.

### Interpretation and limitation

The structure makes future evidence easier to retain and trace, but it does not itself demonstrate software quality or DevOps outcomes.

### Impact and next action

The next report-relevant work is `TDD-01`: create the traceability matrix, then record the resulting acceptance-test catalogue and fixtures.

## LOG-2026-11-02-02 — Lean .NET direction selected with an early safety gate

**Phase/task:** `ARC-01`\
**Specification trace:** All P0; `QR-01` to `QR-05`, `QR-13`\
**Thesis theme:** Architecture decision, risk management, and method\
**Environment:** Project documentation only\
**Question or hypothesis:** Can a deliberately small .NET platform provide both a realistic DevOps case study and a manageable C# learning path within the project timeframe?

### Method or change

Selected the lean .NET direction: Razor Pages, small Leaflet integration, Identity, EF Core/Npgsql/PostGIS, one Worker Service, fixture/live provider boundary, Docker Compose, and Hetzner. Defined a one-week foundation safety gate before broad implementation.

### Evidence

- Technical decision: [plan.md](../../specs/active/plan.md#1-decision-record)
- Scope guardrails: [plan.md](../../specs/active/plan.md#3-scope-guardrails)
- Foundation gate: [plan.md](../../specs/active/plan.md#phase-1--net-test-foundation-and-safety-gate)
- Backlog record: [tasks.md](../../specs/active/tasks.md#phase-1--technical-planning-and-architecture)
- AI assistance and independent verification: The alternatives were researched against the project specification, historic thesis context, and official framework documentation. The decision remains subject to the documented foundation gate; no runtime feasibility result is claimed yet.

### Observed result

This is a planning decision only. No .NET solution, test, container, database, worker, or deployment has yet been executed.

### Interpretation and limitation

The decision creates a controlled learning path and avoids parallel implementation. Its actual feasibility must be demonstrated by the foundation safety gate, not assumed from documentation.

### Impact and next action

Complete `TDD-01` and `TDD-02` before the foundation work begins. If the safety gate fails, record the evidence and make an early Django-pivot decision rather than rewriting late.

## LOG-2026-11-02-03 — Local DarkVessels repository foundation created

**Phase/task:** `INF-00`\
**Specification trace:** Project foundation; no product behaviour claimed\
**Thesis theme:** Reproducibility, configuration baseline, and traceability\
**Environment:** Local macOS workspace; .NET SDK `10.0.402`; no Git remote configured\
**Question or hypothesis:** Can a small, named source home be established without prematurely implementing platform behaviour?

### Method or change

Renamed the local project root to `DarkVessels`. Added a classic `DarkVessels.sln`, repository hygiene files, a project README, and the validated planning/evidence documents. Created the initial local Git commit.

### Evidence

- Commit: `be1d656` — `chore: initialise DarkVessels workspace`
- Solution: [DarkVessels.sln](../../DarkVessels.sln)
- Repository rules: [`.gitignore`](../../.gitignore) and [`.gitattributes`](../../.gitattributes)
- Project orientation: [README.md](../../README.md)
- AI assistance and independent verification: AI created the initial repository structure; `git status`, the configured remote list, and `dotnet sln DarkVessels.sln list` were checked locally.

### Observed result

The project folder is `/Users/elinakamby/Documents/ChatGPT/DarkVessels`. The local Git worktree was clean immediately after commit `be1d656`, no remote was configured, and the classic solution opened successfully but intentionally contained no application projects.

### Interpretation and limitation

This is a reproducible source-control and documentation baseline, not evidence that the application, tests, containers, CI/CD, database, worker, or deployment exists or works.

### Impact and next action

When the empty GitHub repository is created, add it as `origin` and push the existing `main` branch. Continue with `TDD-01` before creating application projects.

## LOG-2026-11-02-04 — P0 acceptance scenarios and traceability specified

**Phase/task:** `TDD-01`, `TDD-02`
**Specification trace:** All P0 stories; P0 functional requirements; `QR-01`, `QR-03` to `QR-05`, `QR-07`, `QR-12`, `QR-14`, `QR-15`
**Thesis theme:** Test-driven development, traceability, and software quality
**Environment:** Project documentation only; no application runtime or live provider configured
**Question or hypothesis:** Can all approved P0 behaviour be expressed as stable, testable scenarios before implementation details are chosen?

### Method or change

Created a P0 traceability matrix and a technology-neutral Given/When/Then acceptance-test catalogue. The catalogue defines fixture/default, controlled fake-provider, browser, live-opt-in, and deployment-verification routes. Negative, ownership-denial, no-offer, `no_data`, failure, and simulated-marker cases were included explicitly.

### Evidence

- Traceability matrix: [traceability.md](../testing/traceability.md)
- Acceptance-test catalogue: [acceptance-catalogue.md](../../specs/verification/acceptance-catalogue.md)
- Backlog update: [tasks.md](../../specs/active/tasks.md)
- AI assistance and independent verification: AI assisted the scenario drafting. The catalogue was checked against every P0 story acceptance criterion in [specs.md](../../specs/active/specs.md); no test execution or implementation result was inferred from the documents.

### Observed result

The catalogue contains 38 stable scenarios that map all 41 P0 user-story acceptance criteria to a planned test layer, implementation slice, and future evidence route. All scenarios are marked specified, not automated or passed.

### Interpretation and limitation

The result provides a test-first implementation contract and prevents default tests from accidentally relying on live Copernicus. It does not prove the selected architecture, fixture data, C# tests, database mapping, or application behaviour yet.

### Impact and next action

`TDD-01` and `TDD-02` are complete. The next test-design task is `TDD-03`, which must define versioned fixtures and initial configured request bounds before C# test code is created.

## LOG-2026-11-02-05 — Fixture contract and offline test policy drafted

**Phase/task:** `TDD-03`, `TDD-04`
**Specification trace:** `US-00` to `US-05`, `US-07`, `US-09`, `US-11`, `US-12`, `US-14`; `QR-02` to `QR-10`
**Thesis theme:** Testability, reproducibility, configuration, and performance-evidence discipline
**Environment:** Project fixture/design artefacts only; no application runtime, database, live provider, or credentials configured
**Question or hypothesis:** Can a safe, deterministic fixture set and offline-first test policy support the P0 workflow without inventing runtime evidence?

### Method or change

Created a versioned `fixtures/v1` manifest with safe organisations, role identities, GeoJSON AOIs, deterministic offers/outcomes, simulated marker data, safe error messages, and a clearly simulated preview asset. Defined provisional configurable request bounds and a test strategy that separates default offline, PostGIS, browser, live-provider, and deployment verification paths.

### Evidence

- Fixture contract: [fixture-contract.md](../../specs/verification/fixture-contract.md)
- Test strategy: [test-strategy.md](../testing/test-strategy.md)
- Versioned fixture manifest: [manifest.json](../../fixtures/v1/manifest.json)
- AI assistance and independent verification: AI assisted the initial fixture shape and policy. JSON syntax, declared fixture references, and source-mode separation were checked locally; no application outcome or performance measurement is claimed.

### Observed result

The repository contains a fixture contract and a versioned safe fixture set. The documents define provisional bounds, fixture/default source mode, and explicit live-test safeguards. No C# test, provider call, PostGIS run, browser run, or live Copernicus check has run.

### Interpretation and limitation

The fixture data makes the planned test paths concrete and reproducible, but its values and the Compose-based PostGIS approach remain recommendations pending Gate A validation. Fixture data cannot demonstrate live-provider performance or production-scale behaviour.

### Impact and next action

`TDD-03` and `TDD-04` are in review. Draft the minimal domain, lifecycle, security, UI-flow, and operational designs next; then request Gate A validation before creating .NET test projects.

## LOG-2026-11-02-06 — Minimal architecture drafted for Gate A

**Phase/task:** `ARC-02` to `ARC-07`
**Specification trace:** All P0 stories; `FR-01` to `FR-10`, `FR-14` to `FR-16`, `FR-18` to `FR-24`; `QR-02` to `QR-15`
**Thesis theme:** Architecture, security, testability, operations, and deployment design
**Environment:** Project design documentation only; no .NET project, database, worker, container, server, or provider runtime configured
**Question or hypothesis:** Can a small modular-monolith design make the approved P0 workflow testable, deployable, and safe without reintroducing historical-platform complexity?

### Method or change

Drafted the P0 domain vocabulary, ownership/resource boundary, persisted lifecycle, checkout and worker idempotency approach, fixture/live provider contract, Razor Pages flow, configuration/redaction rules, operational record, health checks, CI shape, and Hetzner exposure recommendation. Collected the remaining owner decisions in a Gate A review record.

### Evidence

- Domain/lifecycle/provider design: [minimal-domain-and-lifecycle.md](../architecture/minimal-domain-and-lifecycle.md)
- Security/UI/operations design: [security-ui-operations.md](../architecture/security-ui-operations.md)
- Approval record: [gate-a-review.md](../architecture/gate-a-review.md)
- AI assistance and independent verification: AI assisted the design synthesis. The design was checked against the approved specification, P0 acceptance catalogue, and fixture/test-policy documents. No runtime feasibility, security, performance, or deployment result is claimed.

### Observed result

The architecture documents define a lean proposed design and identify explicit Gate A validation items: provisional bounds, operator scope, test-runtime choice, collection/live-delivery policy, and Hetzner exposure. No source code, automated test, container, database, provider call, or deployment has run.

### Interpretation and limitation

The documents reduce the risk of implementing untestable or over-scoped behaviour, but they are planning evidence only. The design must be approved and then proven by the .NET foundation safety gate.

### Impact and next action

The design tasks are in review. Obtain Gate A project-owner validation before creating the first .NET domain test project and beginning the red → green → refactor sequence.

## LOG-2026-11-02-07 — Gate A approved and first DateRange TDD slice completed

**Phase/task:** Gate A; `DEV-01`; `AT-SEL-02`
**Specification trace:** `US-01` AC2; `FR-02`; `QR-01`; `QR-02`
**Thesis theme:** Test-driven development, architecture validation, and software quality
**Environment:** Local macOS workspace; .NET SDK `10.0.402`; xUnit test project; fixture/default source policy only
**Question or hypothesis:** Can the approved .NET foundation support one small domain rule through a visible red → green cycle before broader platform work begins?

### Method or change

The project owner approved Gate A as recommended. Created only `DarkVessels.Domain` and `DarkVessels.Domain.Tests`, then wrote the reversed-date test before the `DateRange` implementation. The first test run was compile-red because the domain namespace/type did not exist. A minimal compiling shell made the test behaviourally red. The smallest validation branch was then added.

### Evidence

- Gate approval: [gate-a-review.md](../architecture/gate-a-review.md)
- Test: [DateRangeTests.cs](../../tests/DarkVessels.Domain.Tests/Selections/DateRangeTests.cs)
- Implementation: [DateRange.cs](../../src/DarkVessels.Domain/Selections/DateRange.cs)
- Commit: `d2ef521` — `feat: validate date ranges through TDD`
- Test command: `dotnet test DarkVessels.sln --no-restore` with project-local SDK/package locations
- AI assistance and independent verification: AI assisted the test and minimal implementation. The test was executed locally in three observable states: missing-type compile failure, assertion failure (`expected false`, `actual true`), then one passing test.

### Observed result

The green test run passed `1` test, with `0` failures and `0` skipped tests. The implemented rule returns an `endDate` / `end_before_start` field error when the end date precedes the start date. No network, live Copernicus credential, database, container, worker, or browser test was used.

### Interpretation and limitation

This proves one small domain validation rule and the local xUnit feedback loop. It does not yet prove valid-range bounds, lifecycle behaviour, fixture provider behaviour, PostGIS persistence, authorisation, worker processing, or deployment.

### Impact and next action

The first statement of the foundation safety gate is now evidenced. Continue with the queued-to-acquiring lifecycle test, then the terminal-state test before introducing infrastructure-dependent work.

## LOG-2026-11-02-08 — Lifecycle and deterministic fixture-offer TDD slices completed

**Phase/task:** `DEV-01`; `AT-LIFE-01`; `AT-LIFE-02`; `AT-OFFER-01`; `AT-FIX-01`\
**Specification trace:** `US-03` AC1; `US-05` AC1-2; `US-12` AC4; `FR-04`; `FR-05`; `FR-09`; `FR-22`; `QR-01`; `QR-03`; `QR-05`\
**Thesis theme:** Test-driven development, deterministic fixtures, and lifecycle quality\
**Environment:** Local macOS workspace; .NET SDK `10.0.402`; xUnit; no database, Docker, live credential, or network dependency\
**Question or hypothesis:** Can the foundation express a durable investigation lifecycle and fixture offer lookup as small, repeatable domain/component behaviours before web or worker infrastructure exists?

### Method or change

Wrote lifecycle tests before adding the smallest state-machine behaviour: a queued investigation starts acquiring at an injected deterministic time, a failed active investigation records a terminal time, and an attempted transition from a terminal state is rejected. Wrote a fixture-offer component test before the provider existed, then made it load the committed `fixtures/v1/offers.json` data rather than hand-built test data.

### Evidence

- Commit: `fdd715a` — `feat: start queued investigations through TDD`
- Commit: `e6e9626` — `feat: protect terminal investigation states`
- Commit: `b379777` — `feat: provide deterministic fixture offers`
- Tests: [InvestigationTests.cs](../../tests/DarkVessels.Domain.Tests/Investigations/InvestigationTests.cs) and [FixtureOfferProviderTests.cs](../../tests/DarkVessels.Domain.Tests/Offers/FixtureOfferProviderTests.cs)
- Implementations: [Investigation.cs](../../src/DarkVessels.Domain/Investigations/Investigation.cs) and [FixtureOfferProvider.cs](../../src/DarkVessels.Domain/Offers/FixtureOfferProvider.cs)
- Fixture source: [offers.json](../../fixtures/v1/offers.json)
- AI assistance and independent verification: AI assisted the test/implementation sequence. Each slice was first observed compile-red or assertion-red, then run green locally. The completed four-test lifecycle set and five-test domain/component set were observed without network access.

### Observed result

`Investigation.StartAcquiring` changes only a queued investigation to `Acquiring` and records the supplied UTC time. `MarkFailed` permits only active investigations, records a terminal timestamp, and terminal investigations reject another transition. Repeated lookup of `selection-valid-s1` returned the known `offer-fixture-s1-001` fixture offer on both calls. The default fixture component made no live-provider or network call.

### Interpretation and limitation

This provides small, repeatable evidence for state transitions and deterministic fixture lookup. It does not prove a persisted worker claim, full acquisition, order idempotency, identity/organisation access, or a user-visible workflow.

### Impact and next action

The domain/fixture portion of `DEV-01` is evidenced. Continue with the real PostGIS AOI persistence boundary, then separately prove a persisted worker and buyer/analyst access before evaluating the foundation safety gate.

## LOG-2026-11-02-09 — Real PostGIS AOI persistence proven with an explicit local profile

**Phase/task:** `DEV-01`; foundation safety-gate statement 2; spatial-persistence portion of `AT-SEL-01`\
**Specification trace:** `US-01` AC1 and AC3; `FR-01`; `FR-19`; `QR-01`; `QR-02`; `QR-03`; `QR-05`\
**Thesis theme:** Test-driven development, real-database integration quality, reproducible local test infrastructure, and critical reflection\
**Environment:** Local macOS workspace; .NET SDK `10.0.402`; EF Core `10.0.13`; Npgsql/PostGIS `10.0.3`; Docker/Colima; isolated loopback PostgreSQL/PostGIS\
**Question or hypothesis:** Can a bounded WGS84 AOI persist and reload through the actual PostgreSQL/PostGIS engine while the normal test suite remains independent of Docker?

### Method or change

Created `DarkVessels.Infrastructure` and an explicit `DarkVessels.Infrastructure.IntegrationTests` project. The persistence test was written first against a non-existent persistence namespace and observed compile-red. A minimal context/entity made it compile, then a real PostGIS run failed because EF attempted to model the polygon internals without the NetTopologySuite configuration. Added only the Npgsql/NetTopologySuite option and explicit `geometry(Polygon,4326)` mapping needed to make that test pass.

Created the local-only `integration` Compose profile, bound to `127.0.0.1:54329`. Its first start failed because the current official image had no `linux/arm64/v8` manifest. The profile was explicitly set to `linux/amd64`, after which the local Colima environment started it successfully. The test database and network were torn down after each verification run.

### Evidence

- Commit: `228eec2` — `feat: prove PostGIS AOI persistence through TDD`
- Test: [DataSelectionPersistenceTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Persistence/DataSelectionPersistenceTests.cs)
- Mapping: [DataSelectionDbContext.cs](../../src/DarkVessels.Infrastructure/Persistence/DataSelectionDbContext.cs)
- Local profile and runbook: [compose.test.yml](../../compose.test.yml) and [postgis-integration.md](../testing/postgis-integration.md)
- Targeted command: the `PostGIS`-trait test ran with an explicitly supplied loopback test connection; it passed `1` test with `0` failures.
- Ordinary command with Docker stopped and no connection configured: `dotnet test DarkVessels.sln --no-restore` passed `5` tests, skipped `1` explicit PostGIS test, and had `0` failures.
- Image observation: `postgis/postgis:17-3.6` resolved locally to `sha256:1ac10b2551ba84ae05db8e7da477afcd0a3fede99bcb7705da2ee157390cb095`.
- AI assistance and independent verification: AI assisted the minimal mapping and test-profile design. The compile-red, mapping-red, architecture compatibility failure, green spatial run, ordinary-suite skip, and teardown were all checked locally.

### Observed result

The real database saved and reloaded the known fixture-shaped polygon with `buyer-a`, `org-alpha`, its inclusive dates, `sentinel-1`, SRID `4326`, first coordinate `(10, 56)`, and topological equality. The normal test suite did not start Docker or open a database connection. The PostGIS profile is only an explicit local test harness and is not running after teardown.

### Interpretation and limitation

This is credible evidence for the spatial persistence seam and the offline-default test policy. It does not prove the entire `AT-SEL-01` user flow, migrations, browser mapping, authorisation, production database operations, or performance. The current image requires amd64 emulation on this machine, so neither startup time nor test duration is performance evidence. The initial proof uses `EnsureCreatedAsync`; migrations remain future work.

### Impact and next action

Foundation safety-gate statement 2 is now evidenced. Keep the profile test-only. Build the application/worker and persisted access slices next; do not treat this local Compose file as deployment infrastructure.

## LOG-2026-11-02-10 — CI/CD and Hetzner work deferred for owner-present execution

**Phase/task:** Delivery sequencing; `DEV-10`; `DEV-11`\
**Specification trace:** `QR-07`; `QR-13`\
**Thesis theme:** Scope control, reproducibility, and transparent collaboration\
**Environment:** Project planning/documentation only; no CI/CD workflow, deployment configuration, remote server, or Hetzner action performed\
**Question or hypothesis:** How can later infrastructure work remain deliberate and reviewable while the fixture-mode platform is still being built?

### Method or change

The project owner requested that CI/CD pipelines, deployment YAML, and Hetzner configuration wait until the platform is ready and the owner can be present. Added an explicit owner-present boundary to the technical plan and task backlog. Kept the already-verified `compose.test.yml` narrowly classified as a local, disposable PostGIS test harness rather than deployment configuration.

### Evidence

- Delivery boundary: [plan.md](../../specs/active/plan.md#owner-present-infrastructure-boundary)
- Backlog rule: [tasks.md](../../specs/active/tasks.md#working-rules)
- Local test-harness distinction: [postgis-integration.md](../testing/postgis-integration.md)
- AI assistance and independent verification: AI converted the owner instruction into explicit scope constraints. The affected documents were checked for a clear separation between local test support and CI/deployment/server work.

### Observed result

No GitHub Actions or other CI/CD workflow, deployment Dockerfile/Compose configuration, reverse proxy/TLS setup, secret provisioning, or Hetzner resource has been created, changed, or accessed. The next platform work remains application and test implementation.

### Interpretation and limitation

This reduces accidental external changes and reserves deployment decisions for joint review. It does not remove the future DevOps/Hetzner requirements; it changes their sequence and collaboration condition only.

### Impact and next action

Complete the fixture-mode platform first. When it reaches the planned infrastructure phase, stop for an owner-present review before creating a pipeline, deployment YAML, or server configuration.

## LOG-2026-11-02-11 — Repeat mock checkout confirmation is idempotent at the domain seam

**Phase/task:** `DEV-01`; repeat-confirmation portion of `AT-CHK-02`\
**Specification trace:** `US-11` AC3; `FR-03`; `FR-04`; `FR-20`; `QR-01`; `QR-02`; `QR-12`\
**Thesis theme:** Test-driven development, idempotency design, and scope limitation\
**Environment:** Local macOS workspace; .NET SDK `10.0.402`; xUnit; no Docker, database, live provider, or network dependency\
**Question or hypothesis:** Can the domain/application seam prevent an accidental repeated simulated checkout confirmation from creating a second logical order or queued investigation?

### Method or change

Wrote the repeated-confirmation test before the checkout namespace existed, producing a compile-red state. Added the smallest `CheckoutConfirmationService`, purchase-order aggregate, and storage seam; its deliberately incomplete first behaviour created two orders on repeat confirmation and made the test assertion-red. Added the smallest lookup branch: return an existing order for the same confirmation ID before generating or storing another order.

### Evidence

- Commit: `6cd6118` — `feat: make mock checkout confirmation idempotent`
- Historical test: [CheckoutConfirmationServiceTests.cs at commit `6cd6118`](https://github.com/mitanuriel/DarkVessels/blob/6cd6118c528aca70df140990c6cc6a67f82792ec/tests/DarkVessels.Domain.Tests/Checkout/CheckoutConfirmationServiceTests.cs)
- Historical implementation: [CheckoutConfirmation.cs at commit `6cd6118`](https://github.com/mitanuriel/DarkVessels/blob/6cd6118c528aca70df140990c6cc6a67f82792ec/src/DarkVessels.Domain/Checkout/CheckoutConfirmation.cs)
- Targeted green run: `1` passed, `0` failed.
- Normal domain run: `6` passed, `0` failed. The separately configured PostGIS test remained skipped without a local connection.
- AI assistance and independent verification: AI assisted the small service/storage seam. The missing-namespace compile failure, two-order assertion failure, and green test were independently executed locally.

### Observed result

Two calls with `checkout-confirmation-001` returned the same logical order ID. The in-memory test store contained exactly one order linked to `selection-valid-s1` and `offer-fixture-s1-001`, owned by `buyer-a` in `org-alpha`, with exactly one queued investigation. Only one generated order ID was consumed.

### Interpretation and limitation

This proves sequential retry semantics at a testable domain seam. It does **not** prove exactly-once behaviour for concurrent requests or process failures: the current in-memory store has no transaction or unique constraint. A later PostgreSQL integration test must enforce unique checkout-confirmation and investigation-per-order constraints inside one transaction before the full `AT-CHK-02` scenario can be claimed.

### Impact and next action

The checkout domain vocabulary is ready for a real persistence implementation later. Continue building the fixture-mode platform and preserve this distinction between sequential domain behaviour and durable transactional proof.

## LOG-2026-11-02-12 — `no_data` is an explicit terminal lifecycle outcome

**Phase/task:** `DEV-01`; lifecycle portion of `AT-LIFE-02`; future worker input for `AT-LIVE-03`\
**Specification trace:** `US-04` AC3; `US-05` AC2; `FR-04`; `QR-01`; `QR-02`; `QR-08`\
**Thesis theme:** Test-driven development and explicit failure/outcome modelling\
**Environment:** Local macOS workspace; .NET SDK `10.0.402`; xUnit; no Docker, database, live provider, or network dependency\
**Question or hypothesis:** Can the lifecycle distinguish a valid no-result outcome from a failed investigation before a fixture worker is introduced?

### Method or change

Wrote a `MarkNoData` test before the transition existed, then added the smallest domain method. The method permits `NoData` only from `Acquiring`, records the supplied terminal time, and reuses the existing terminal-state protection.

### Evidence

- Commit: `4e43a93` — `feat: complete investigations with no data`
- Test: [InvestigationTests.cs](../../tests/DarkVessels.Domain.Tests/Investigations/InvestigationTests.cs)
- Implementation: [Investigation.cs](../../src/DarkVessels.Domain/Investigations/Investigation.cs)
- Targeted green run: `1` passed, `0` failed.
- Fast domain suite: `7` passed, `0` failed.
- AI assistance and independent verification: AI assisted the minimal transition. The missing-method compile failure and passing test were executed locally.

### Observed result

An acquiring investigation changes to the terminal `NoData` state and records the deterministic terminal timestamp. It is therefore not represented as a system failure or left running after a valid no-result outcome.

### Interpretation and limitation

This proves one pure lifecycle rule. It does not yet prove provider classification, safe user wording, persisted state, worker execution, or a live source request without matching data.

### Impact and next action

Use this transition in the next persisted fixture-worker processor test. That test must prove a queued record reaches `NoData` in PostgreSQL/PostGIS and that a second delivery does not create another effect.

## LOG-2026-11-03-01 — Fixture processor persists a deterministic `no_data` outcome

**Phase/task:** `DEV-01`; foundation safety-gate statement 3; persisted portions of `AT-LIFE-01`; support for the future `AT-LIVE-03` outcome classification\
**Specification trace:** `US-03` AC1; `US-04` AC3; `US-05` AC1-2; `FR-04`; `FR-05`; `FR-09`; `QR-01`; `QR-02`; `QR-03`; `QR-05`; `QR-08`\
**Thesis theme:** Test-driven development, fixture-mode worker/persistence integration, reproducible local testing, and critical reflection\
**Environment:** Local macOS workspace; .NET SDK `10.0.402`; xUnit; EF Core/Npgsql/PostGIS; explicit disposable loopback PostGIS profile; no hosted worker, live provider, CI/CD, or Hetzner resource\
**Question or hypothesis:** Can a queued deterministic fixture investigation cross a testable processor/persistence boundary, record a safe `no_data` terminal outcome, and leave no sequential repeat effect?

### Method or change

Wrote the real-PostGIS worker test before the worker namespace/type existed, producing a compile-red state. Added a deliberately small `FixtureInvestigationProcessor` rather than a hosted Worker Service: it reads one queued `fixture` investigation, advances it through the existing domain lifecycle with an injected clock, and supports only the known `no_data` fixture outcome. The first compiling processor returned no work, making the test assertion-red. Added the minimal queued-record query and terminal persistence branch. The shared PostGIS test collection serialises the two tests that initialise the same disposable database.

### Evidence

- Commit: `beae4e5` — `feat: persist fixture worker no-data outcomes`
- Processor: [FixtureInvestigationProcessor.cs](../../src/DarkVessels.Infrastructure/Workers/FixtureInvestigationProcessor.cs)
- Real-database test: [FixtureInvestigationProcessorTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Workers/FixtureInvestigationProcessorTests.cs)
- Shared local test guard: [PostGisTestProfile.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/PostGisTestProfile.cs)
- Targeted real-database run: the fixture-processor test passed `1`, failed `0`.
- Full opt-in PostGIS category run: passed `2`, failed `0`.
- Ordinary offline checks after teardown: domain tests passed `7`, failed `0`; the integration project skipped its `2` opt-in PostGIS tests with no failures.
- Local profile/runbook: [postgis-integration.md](../testing/postgis-integration.md)
- AI assistance and independent verification: AI assisted the test-first slice and minimal mapping/processor design. The compile-red, assertion-red, targeted green, two-test PostGIS green, ordinary offline checks, and PostGIS teardown were independently run locally.

### Observed result

The real local database stored a queued `fixture` investigation with the deterministic `no_data` outcome. One processor invocation reloaded it as `NoData`, retained the source/outcome metadata, persisted deterministic acquiring and terminal timestamps, and stored the safe message code `no_matching_renderable_result`. A second sequential invocation returned no queued fixture work. The disposable container and network were stopped and removed after verification.

### Interpretation and limitation

This is evidence for a narrow fixture processor/persistence boundary and for persisting a valid no-result classification. It does **not** prove a hosted background Worker Service, a live-Copernicus request, user-facing explanation text, provenance/result storage, retries, or end-to-end browser flow. Repeated delivery was tested sequentially only: there is no database transaction/row lock/atomic claim or concurrent-worker test, so exactly-once processing is not claimed. The processor currently supports only `fixture` / `no_data`; unsupported or missing outcomes throw before a save and therefore remain queued. The early `EnsureCreatedAsync` setup still requires a migration-based test strategy when the schema evolves.

### Impact and next action

Foundation safety-gate statement 3 is now evidenced at the processor boundary. The remaining safety-gate proof is a deliberately narrow persisted buyer/analyst resource-access slice (`FND-02`), before the broader sign-in and UI work in `DEV-02`. Keep the local profile test-only and do not introduce hosted-worker, CI/CD, deployment, or Hetzner configuration here.

## LOG-2026-11-03-02 — Persisted access proof completes the .NET foundation safety gate

**Phase/task:** `FND-02`; `FND-01`; persisted-resource portions of `AT-AUTH-03` and `AT-AUTH-04`\
**Specification trace:** `US-00` AC3-5; `FR-18`; P0 role portion of `FR-23`; `QR-01`; `QR-02`; `QR-12`; `QR-14`\
**Thesis theme:** Test-driven development, persisted authorisation boundaries, integration quality, and technology-risk management\
**Environment:** Local macOS workspace; .NET SDK `10.0.402`; xUnit; EF Core/Npgsql/PostGIS; explicit disposable loopback PostGIS profile; no Identity/session host, browser, live provider, CI/CD, or Hetzner resource\
**Question or hypothesis:** Can a small server-side persisted-resource seam safely differentiate buyer, analyst, cross-organisation, and operator visibility before full authentication/UI scaffolding is introduced?

### Method or change

Wrote four real-PostGIS tests before the access namespaces/types existed, producing compile-red errors. Added only a validated test-side `RequestingUser` context, three platform roles, and a `DataSelectionReadService`; its first compiling implementation returned no records. The resulting behaviour-red run had `3` failed tests and `1` passing operator-denial test. Added server-side EF filters before materialisation: a buyer must match both owner and organisation, an analyst must match organisation, and operator/unknown roles receive an empty query. The read seam uses `AsNoTracking`; denied lookup returns `null` rather than a customer record. The test collection serialises the shared dedicated database and resets its selection rows before each access case.

### Evidence

- Commit: `674a53c` — `feat: enforce persisted selection access`
- Tests: [PersistedDataSelectionAccessTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Access/PersistedDataSelectionAccessTests.cs)
- Domain context: [PlatformRole.cs](../../src/DarkVessels.Domain/Access/PlatformRole.cs) and [RequestingUser.cs](../../src/DarkVessels.Domain/Access/RequestingUser.cs)
- Filtered read seam: [DataSelectionReadService.cs](../../src/DarkVessels.Infrastructure/Access/DataSelectionReadService.cs)
- Compile-red: missing domain/infrastructure access namespaces and `DataSelectionReadService`.
- Behaviour-red: `3` failed, `1` passed; the compiling skeleton returned no buyer/analyst records while the default-deny operator case already passed.
- Focused green run: `4` passed, `0` failed.
- Full opt-in PostGIS category run: `6` passed, `0` failed.
- Ordinary offline checks after teardown: domain tests passed `7`, failed `0`; the integration project skipped its `6` opt-in PostGIS tests with `0` failures.
- AI assistance and independent verification: AI assisted the test-first slice and reviewed the scope. The compile-red, behaviour-red, focused green, full PostGIS green, ordinary offline checks, and PostGIS teardown were independently run locally.

### Observed result

Against the real local database, Buyer A saw only Buyer A's selection; Analyst A saw Buyer A and Buyer B's same-organisation selections; Buyer C could not resolve an `org-alpha` record; and the platform operator received neither a list nor a customer selection. The role/resource predicates were applied before result materialisation. The disposable container and network were stopped and removed after verification.

### Interpretation and limitation

This is evidence for the narrow persisted-resource access boundary required by the safety gate. It does **not** authenticate anyone or establish a browser/HTTP denial response. A later web layer must create `RequestingUser` only from trusted authenticated identity claims, never from request input. The slice has no paging, selection-create/update enforcement, full order/result access, operator diagnostics, or user-facing error route. The broad test-database reset is safe only because `PostGisTestProfile` permits a dedicated loopback test database and the xUnit collection disables parallel execution.

### Impact and next action

All four foundation safety-gate statements now have observed evidence. The explicit decision is to **continue with .NET for the fixture-mode MVP**. This is a feasibility/learning-risk decision, not full P0, production, or deployment readiness. `FND-01` and `FND-02` are complete; begin `DEV-02` with the smallest sign-in/identity integration slice while retaining the established fixture, TDD, and owner-present infrastructure boundaries.

## LOG-2026-11-03-03 — Fixture Identity sign-in and role boundary proven locally

**Phase/task:** `DEV-02`; partial `AT-AUTH-01`, `AT-AUTH-02`, and `AT-AUTH-04`\
**Specification trace:** `US-00` AC1-2 and role portions of AC4-5; `FR-18`; P0 role portion of `FR-23`; `QR-01`; `QR-03`; `QR-12`; `QR-14`\
**Thesis theme:** Test-driven development, web/integration quality, secure fixture handling, and critical reflection\
**Environment:** Local macOS workspace; .NET SDK `10.0.402`; ASP.NET Core Razor Pages/Identity; xUnit `WebApplicationFactory`; runtime-generated fixture password; shared in-memory SQLite test store; no Docker, live provider, CI/CD, Hetzner, public endpoint, or real user account\
**Question or hypothesis:** Can a bounded Razor Pages/Identity slice establish a safe fixture session and enforce the first browser-facing role boundary without committing credentials or relying on external infrastructure?

### Method or change

Created a deliberately small Razor Pages project and web-integration-test project. The first test expected an anonymous request to `/selections/new` to redirect to sign-in; the empty shell returned `404` (behaviour-red). Added Identity cookie configuration, a custom user carrying organisation/display data, trusted session claims, an antiforgery-protected login page, and a Buyer/Maritime Analyst-protected selection placeholder.

The fixture user file is embedded in the web assembly; the test host creates a random non-production password at runtime and seeds the five fixture identities into an ephemeral SQLite store. A test-host configuration attempt made too late initially produced a missing connection-string failure. Moving it to host construction exposed a second failure because PostgreSQL and SQLite providers had both been registered. The composition was changed so the provider is selected before EF service registration. Finally, an operator role test observed normal interactive cookie behaviour—a redirect to an access-denied route rather than an HTTP `403`—so a safe access-denied page and assertion were added.

### Evidence

- Commit: `4f1a6e9` — `feat: add fixture identity sign-in slice`
- Web composition: [Program.cs](../../src/DarkVessels.Web/Program.cs)
- Fixture identity implementation: [FixtureIdentitySeeder.cs](../../src/DarkVessels.Web/Identity/FixtureIdentitySeeder.cs), [FixtureUserCatalog.cs](../../src/DarkVessels.Web/Identity/FixtureUserCatalog.cs), and [ApplicationUserClaimsPrincipalFactory.cs](../../src/DarkVessels.Web/Identity/ApplicationUserClaimsPrincipalFactory.cs)
- Pages: [Login.cshtml.cs](../../src/DarkVessels.Web/Pages/Account/Login.cshtml.cs), [New.cshtml.cs](../../src/DarkVessels.Web/Pages/Selections/New.cshtml.cs), and [AccessDenied.cshtml](../../src/DarkVessels.Web/Pages/Account/AccessDenied.cshtml)
- Tests: [SelectionAccessTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Authentication/SelectionAccessTests.cs) and [DarkVesselsWebFactory.cs](../../tests/DarkVessels.Web.IntegrationTests/Authentication/DarkVesselsWebFactory.cs)
- Behaviour-red: the empty Razor Pages shell returned `404` where an anonymous challenge was expected.
- Compile-red: the sign-in test initially referenced the absent test-host `FixturePassword` seam.
- Observed integration defects: late test configuration caused a missing identity connection; mixed Npgsql/SQLite registration caused an EF provider conflict; both were corrected before the green run.
- Final web suite: `4` passed, `0` failed.
- Ordinary full suite: domain tests passed `7`; web tests passed `4`; the `6` explicit PostGIS tests were skipped without a configured connection; no failures were observed.
- AI assistance and independent verification: AI assisted the test-first and composition work. The red states, two host-composition failures, role-denial behaviour, final web suite, and ordinary suite were independently executed locally.

### Observed result

An anonymous request to the selection placeholder redirected to login. Buyer A and Analyst A each signed in with a cookie-backed session and saw their fixture display name, organisation, and role. The platform operator signed in but was redirected to a safe access-denied page that did not contain `org-alpha`. The source contains no fixture password; the test host generated it in memory.

### Interpretation and limitation

This is credible local evidence for a small sign-in/session boundary and role-gated Razor Page. It does **not** prove a real-browser flow, deployment database, Identity migrations, a PostgreSQL Identity round trip, registration/recovery/lockout flows, full record ownership, or an actual selection form. The SQLite setup exists only for isolated Identity tests; real spatial/resource evidence remains in the explicit PostGIS suite. Fixture seeding is configuration-gated but must be restricted to an explicit demo/test environment before any non-test deployment. The session claims have not yet been translated into the domain `RequestingUser` context used by persisted resource reads.

### Impact and next action

`DEV-02` is in progress. The next small test-first slice must construct `RequestingUser` only from the authenticated session claims and demonstrate that an authenticated buyer/analyst retrieves persisted selections through the existing server-side filter. Keep live-provider, CI/CD, deployment, and Hetzner work deferred.

## LOG-2026-11-03-04 — Trusted session claims become a canonical access context

**Phase/task:** `DEV-02`; partial supporting evidence for `AT-AUTH-01` and `AT-AUTH-04`\
**Specification trace:** `US-00` AC1 and role portions of AC4-5; `FR-18`; P0 role portion of `FR-23`; `QR-01`; `QR-12`; `QR-14`\
**Thesis theme:** Test-driven development, web security boundary, integration quality, and critical reflection\
**Environment:** Local macOS workspace; .NET SDK `10.0.402`; ASP.NET Core Razor Pages/Identity; xUnit; `WebApplicationFactory` fixture session test host; no Docker for this slice, live provider, CI/CD, Hetzner, public endpoint, browser, or deployment database\
**Question or hypothesis:** Can the web layer derive the domain access context only from an authenticated cookie identity, reject ambiguous or malformed claim sets without echoing claim values, and keep the current fixture session path working?

### Method or change

Wrote tests that referenced an absent `RequestingUserFactory`, producing a compile-red state. Added a small server-side factory that accepts exactly one authenticated `ClaimsIdentity` and exactly one nonblank name identifier, organisation identifier, and canonical defined `PlatformRole`. It rejects unauthenticated, missing, duplicate, more-than-one-authenticated-identity, numeric, and unknown-role contexts with one generic `UnauthorizedAccessException`.

Registered the factory as a scoped web dependency. The protected selection placeholder now derives its organisation and role from the resulting `RequestingUser`; display name remains a presentation-only session claim. If the conversion fails after cookie authentication, the Razor handler returns `Forbid()` so the configured cookie flow uses the safe access-denied route instead of rendering the page or exposing the claim data. The slice does not read a persisted selection.

### Evidence

- Commit: `8b96ec5` — `feat: derive access context from authenticated claims`
- Factory: [RequestingUserFactory.cs](../../src/DarkVessels.Web/Identity/RequestingUserFactory.cs)
- Page integration: [New.cshtml.cs](../../src/DarkVessels.Web/Pages/Selections/New.cshtml.cs)
- Test-first coverage: [RequestingUserFactoryTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Authentication/RequestingUserFactoryTests.cs)
- Session regression coverage: [SelectionAccessTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Authentication/SelectionAccessTests.cs)
- Compile-red: `RequestingUserFactory` was absent; the focused test project reported three `CS0246` missing-type errors.
- Focused green run: `13` passed, `0` failed.
- Complete web suite: `17` passed, `0` failed.
- Sequential default checks: domain tests passed `7`, failed `0`; the infrastructure integration project passed `0`, skipped its `6` opt-in PostGIS tests, and had `0` failures with no test connection configured.
- Whole-solution runner observation: one `dotnet test DarkVessels.sln --no-restore` invocation reported project XML `Root element is missing` messages and did not finish normally. The project files remained unchanged and individual project checks succeeded, but that invocation is not used as passing evidence.
- AI assistance and independent verification: AI assisted the TDD implementation and a separate code review. The missing-type compile-red state, focused green tests, cookie-session regression suite, and sequential project checks were independently run locally.

### Observed result

The factory produced `RequestingUser` contexts for fixture Buyer, Maritime Analyst, and Platform Operator roles only when the expected canonical claim shape was present. It rejected the tested unauthenticated, missing user/organisation, duplicate user/organisation/role, more-than-one-authenticated-identity, case-variant, numeric, and unknown-role cases with the same generic message. The normal Buyer and Analyst fixture cookie paths still reached the protected selection placeholder, while the operator continued to reach the access-denied route.

### Interpretation and limitation

This is evidence for a narrow server-side claim-normalisation boundary and reduces the risk that a future page obtains ownership context from request values or arbitrary individual claims. The direct factory tests construct `ClaimsPrincipal` values; they are not an HTTP test that forges a malformed cookie. The web tests are an in-memory server, not a real browser or deployment environment. This slice does **not** call `DataSelectionReadService` from the web layer, prove PostGIS through the web host, prove a safe HTTP `404` for an unknown/unowned record, or prove full buyer/analyst resource authorisation. It also does not prove PostgreSQL Identity mapping, Identity migrations, external authentication, or any operational/deployment property.

### Impact and next action

`DEV-02` remains in progress. The next bounded TDD slice is a protected persisted-selection read that passes the trusted `RequestingUser` to the existing server-side filter and returns the same safe HTTP response for unknown and unowned records. Keep map creation, live-provider work, CI/CD, deployment, and Hetzner configuration out of that slice.

## LOG-2026-11-03-05 — Protected selection read proven through web and PostGIS

**Phase/task:** `DEV-02`; partial persisted-selection evidence for `AT-AUTH-03` and `AT-AUTH-04`\
**Specification trace:** `US-00` AC3-5; `FR-18`; P0 role portion of `FR-23`; `QR-01`; `QR-03`; `QR-12`; `QR-14`\
**Thesis theme:** Test-driven development, web/database integration quality, organisation isolation, reproducible local testing, and critical reflection\
**Environment:** Local macOS workspace; .NET SDK `10.0.402`; ASP.NET Core Razor Pages/Identity; xUnit `WebApplicationFactory`; in-memory SQLite Identity store; explicit disposable loopback PostgreSQL/PostGIS test profile; runtime-generated fixture password; no browser, public endpoint, live provider, CI/CD, Hetzner, or deployment database\
**Question or hypothesis:** Can an authenticated fixture cookie be converted to the trusted domain access context, passed to the existing server-side persisted-selection filter, and return safe HTTP behaviour for both visible and non-visible records?

### Method or change

Added an opt-in PostGIS web-test factory that keeps Identity in an in-memory SQLite store but obtains the selection-store connection only from the guarded local test environment. The first test-support build was compile-red because the reusable fixture factory was sealed; it was made extensible without changing application behaviour.

The compiled tests then seeded real PostGIS selections and exercised the absent route. Buyer-own and same-organisation analyst cases were behaviour-red (`200` expected, `404` actual). The two denial cases happened to pass because the missing route also returned `404`; they were not treated as authorisation evidence at that stage.

Added the smallest protected `/selections/{id}` Razor Page. The web project now composes the existing Infrastructure options and `DataSelectionReadService`; the handler derives `RequestingUser` only through the claims factory, guards `Guid.Empty`, and uses the service's `FindVisibleAsync` result. A null result returns a bare `NotFound()` for both unknown and unowned identifiers. The review page renders only requested collection and dates, not owner, organisation, or AOI. The existing role policy denies the platform operator before the handler runs.

### Evidence

- Commit: `a581c56` — `feat: enforce selection reads through web access context`
- Route handler and view: [Details.cshtml.cs](../../src/DarkVessels.Web/Pages/Selections/Details.cshtml.cs) and [Details.cshtml](../../src/DarkVessels.Web/Pages/Selections/Details.cshtml)
- Composition: [Program.cs](../../src/DarkVessels.Web/Program.cs) and [DarkVessels.Web.csproj](../../src/DarkVessels.Web/DarkVessels.Web.csproj)
- Guarded test factory: [PostGisSelectionWebFactory.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/PostGisSelectionWebFactory.cs)
- HTTP/PostGIS tests: [SelectionDetailsAccessTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionDetailsAccessTests.cs)
- Operator and empty-ID regressions: [SelectionAccessTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Authentication/SelectionAccessTests.cs)
- Test-support compile-red: the derived PostGIS factory could not inherit from the sealed shared factory (`CS0549`, `CS0509`, and `CS0115`).
- Behaviour-red: `2` failed and `2` passed; the two success expectations received `404` while the route was absent.
- Focused PostGIS web green run: `4` passed, `0` failed.
- Full web suite with the explicit PostGIS profile: `23` passed, `0` failed.
- Existing Infrastructure PostGIS category, run separately after the web suite: `6` passed, `0` failed.
- After teardown: web suite passed `19`, skipped `4` explicit PostGIS tests, and failed `0`; domain suite passed `7`, failed `0`; Infrastructure suite passed `0`, skipped `6` explicit PostGIS tests, and failed `0`.
- AI assistance and independent verification: AI assisted the test-first slice and independent code review. The compile-red support failure, HTTP behaviour-red state, focused green, full opt-in web run, separate Infrastructure category run, teardown, and ordinary offline checks were independently executed locally.

### Observed result

With three seeded real selections, Buyer A received `200` for Buyer A's selection, and Analyst A received `200` for Buyer B's same-organisation selection. Buyer A's request for Buyer B's selection, Buyer C's request for Buyer A's selection, and Buyer A's unknown-ID request returned the same bare `404` response; the asserted bodies omitted the seeded owner, organisation, collection, dates, and selection IDs. The selection-review page rendered requested collection and dates but not its owner or organisation. The platform operator was redirected to the safe access-denied route before the selection handler, and an empty GUID returned safe `404`. The disposable container and network were removed after verification.

### Interpretation and limitation

This is evidence for one narrow end-to-end server path: cookie claims → canonical `RequestingUser` → existing persisted filter → real local PostGIS → safe HTTP response. It does **not** prove a real browser, PostgreSQL Identity round trip, migrations, selection creation/listing/update, map/AOI validation, offers, checkout, orders, results, operator diagnostics, concurrency, CI/CD, deployment, or a server. The Identity store is SQLite only for the test host; the data-selection store is PostGIS only in the explicit test profile. The Web and Infrastructure PostGIS suites reset the same dedicated database and were run sequentially as separate commands; no cross-assembly serialisation or concurrent-test claim is made. No whole-solution runner result is claimed; the recorded verification is project-level because an earlier whole-solution invocation did not finish normally.

### Impact and next action

`DEV-02` remains in progress, but its trusted cookie-to-persisted-selection read path is now evidenced. The next scope should complete only the remaining access/selection foundation needed to unblock `DEV-03`; do not introduce map rendering, offers, checkout, worker hosting, live-provider, CI/CD, deployment, or Hetzner work into this access slice.

## LOG-2026-11-03-06 — Configured inclusive date bound proven at the domain seam

**Phase/task:** `DEV-03`; partial `AT-SEL-02` and date-range-limit portion of `AT-SEL-03`\
**Specification trace:** `US-01` AC2; `US-02` AC1; `FR-02`; `QR-01`; `QR-02`; `QR-03`; `QR-05`; `QR-09`\
**Thesis theme:** Test-driven development, bounded-resource design, deterministic validation, and critical reflection\
**Environment:** Local macOS workspace; .NET SDK `10.0.402`; xUnit domain tests; no database, Docker, browser, live provider, CI/CD, Hetzner, or deployment environment\
**Question or hypothesis:** Can the approved inclusive 31-calendar-day request bound be represented as a typed domain policy and reject an over-limit date range before any map, persistence, or provider work exists?

### Method or change

Wrote the boundary tests first against an absent `DateRangeLimit`, producing a compile-red state. Added the smallest typed policy with a positive maximum-in-days invariant, then changed `DateRange.TryCreate` to require that policy. The first compiling implementation retained only the reversed-date check; the 32-day boundary test was behaviour-red because it returned a valid range. Added inclusive day counting with `end.DayNumber - start.DayNumber + 1` and the stable `endDate` / `date_range_exceeds_limit` error branch.

The validation accepts `2024-09-09` through `2024-10-09` as exactly 31 inclusive calendar days, which is the approved fixture boundary. The policy is passed directly in this domain slice; configuration binding and web input are intentionally later work.

### Evidence

- Commit: `ca0cb7b` — `feat: enforce configured date range limits`
- Implementation: [DateRange.cs](../../src/DarkVessels.Domain/Selections/DateRange.cs)
- Tests: [DateRangeTests.cs](../../tests/DarkVessels.Domain.Tests/Selections/DateRangeTests.cs)
- Fixture/bound reference: [fixture-contract.md](../../specs/verification/fixture-contract.md) and [manifest.json](../../fixtures/v1/manifest.json)
- Compile-red: the test project reported `CS0246` because `DateRangeLimit` did not exist.
- Behaviour-red: `1` failed and `4` passed; the 32-day input was incorrectly accepted by the first compiling implementation.
- Focused green run: `5` passed, `0` failed.
- Complete domain suite: `11` passed, `0` failed.
- Downstream compilation: the Web integration-test project built successfully with `0` warnings and `0` errors.
- AI assistance and independent verification: AI assisted the test-first slice and a separate review. The compile-red, behaviour-red, focused green, domain regression suite, and downstream build were independently run locally.

### Observed result

The typed policy rejects zero and negative configuration values. With a 31-day maximum, the approved 31-day fixture range is valid; a 32-day range produces only the expected `endDate` / `date_range_exceeds_limit` validation error. A reversed range still takes precedence and produces `endDate` / `end_before_start`.

### Interpretation and limitation

This is narrow evidence for deterministic inclusive date-bound validation and prevents an over-limit range from becoming a valid domain value through this factory. It does **not** bind the policy from configuration, parse browser dates, validate AOI geometry/area, validate collection choice, persist a selection, show a map, initiate an offer search, or prove no persistence side effect through an HTTP form. The fixture/specification permit one or both Sentinel collections, while the current early persistence entity has one `RequestedCollection` field. This slice deliberately does not resolve that cardinality mismatch; it must be decided explicitly before collection validation or selection persistence is expanded.

### Impact and next action

The authenticated persisted-selection access proof is recorded as completed `DEV-02A`, allowing `DEV-03` to begin without claiming all later record types are authorised. Continue with an independently testable AOI validation contract. Before collection/persistence work, reconcile the current singular persisted collection field with the already-approved one-or-both collection contract. Keep map rendering, offer/checkout, worker hosting, live-provider, CI/CD, deployment, and Hetzner work out of the next validation slice.

## LOG-2026-11-03-07 — Structural WGS84 exterior-ring input proven at the domain seam

**Phase/task:** `DEV-03`; partial structural-input evidence for `AT-SEL-02`\
**Specification trace:** `US-01` AC2; `FR-02`; `QR-01`; `QR-02`; `QR-03`; `QR-05`\
**Thesis theme:** Test-driven development, input validation, fixture traceability, and critical reflection\
**Environment:** Local macOS workspace; .NET SDK `10.0.402`; xUnit domain tests; no database, Docker, browser, live provider, CI/CD, Hetzner, or deployment environment\
**Question or hypothesis:** Can the earliest AOI boundary be modelled honestly as a typed, structurally valid WGS84 exterior-ring input before any browser GeoJSON, map, persistence, or spatial-geography behaviour exists?

### Method or change

Wrote the structural-input tests against absent `Wgs84Position`, `Wgs84PolygonInput`, and result types. The initial test build was compile-red. Added the smallest domain-only factory for one exterior ring, deliberately naming it `Wgs84PolygonInput` rather than `AreaOfInterest` because it cannot prove full geographic validity.

The factory returns a field-level `aoi` error for missing input, fewer than four positions, non-finite coordinates, longitude/latitude values outside inclusive WGS84 bounds, an unclosed ring, or fewer than three distinct non-closing vertices. It snapshots accepted positions before validation/exposure. The test project links `fixtures/v1/selections.geojson` and verifies the `selection-valid-s1` exterior ring without moving JSON parsing into the Domain project. Review-driven tests also cover both axes for non-finite/out-of-range values and the inclusive WGS84 edges.

### Evidence

- Implementation: [Wgs84PolygonInput.cs](../../src/DarkVessels.Domain/Selections/Wgs84PolygonInput.cs)
- Tests and test-only fixture adapter: [Wgs84PolygonInputTests.cs](../../tests/DarkVessels.Domain.Tests/Selections/Wgs84PolygonInputTests.cs) and [SelectionFixtureLoader.cs](../../tests/DarkVessels.Domain.Tests/Selections/SelectionFixtureLoader.cs)
- Fixture: [selections.geojson](../../fixtures/v1/selections.geojson)
- Compile-red: the test project reported three `CS0246` missing-type errors for the absent WGS84/polygon result vocabulary.
- Intermediate test correction: the first post-implementation focused run found a named-argument test typo (`CS1739`), corrected before behavioural evidence was recorded. No behaviour-red result is claimed for this slice.
- Focused green runs: `11` passed initially; after review-driven coverage hardening, `15` passed, `0` failed, `0` skipped.
- Complete domain regression suite: `26` passed, `0` failed, `0` skipped.
- Downstream compilation: `DarkVessels.Web` built successfully with `0` warnings and `0` errors.
- AI assistance and independent verification: AI assisted the tests, implementation, documentation, and independent reviews. The compile-red, green runs, regression suite, and downstream build were independently executed locally.

### Observed result

The approved fixture's `selection-valid-s1` ring was accepted in GeoJSON longitude/latitude order and preserved after construction. The factory rejected every tested malformed structural case using stable `aoi` codes: `aoi_required`, `polygon_too_few_positions`, `coordinate_not_finite`, `coordinate_out_of_bounds`, `polygon_not_closed`, and `polygon_insufficient_distinct_vertices`. Mutating the caller's original position list after acceptance did not change the stored ring.

### Interpretation and limitation

This is narrow evidence for a testable domain input boundary only. It does **not** parse browser GeoJSON or verify GeoJSON type, reject holes or `MultiPolygon`, reject bowties/self-intersection, define zero-area or antimeridian semantics, enforce the configured 25 km² geography bound, persist a selection, prove an HTTP no-side-effect response, render a map, search offers, create an order/job, or exercise a database, Docker, network, CI/CD, or deployment environment. The `selection-invalid-bowtie` and `selection-over-area` fixture outcomes remain unresolved by this slice and must be rejected by a later authoritative spatial-validation boundary before selection persistence, offer search, checkout, or job creation.

### Impact and next action

`DEV-03` remains in progress. Design and test the authoritative topology/geography-area validation boundary next, while keeping the current structural input value and its clear limitation. Before persistence behaviour is expanded, reconcile the current singular persisted collection field with the already-approved one-or-both collection contract; only then add the map/form/persistence flow. CI/CD, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-03-08 — PostGIS topology and geographic-area validation proven

**Phase/task:** `DEV-03`; partial topology evidence for `AT-SEL-02` and geographic-area-bound evidence for `AT-SEL-03`\
**Specification trace:** `US-01` AC2; `US-02` AC1; `FR-02`; `QR-01`; `QR-02`; `QR-03`; `QR-05`; `QR-09`\
**Thesis theme:** Test-driven development, spatial-integration quality, configured resource bounds, and critical reflection\
**Environment:** Local macOS workspace; .NET SDK `10.0.402`; xUnit domain/integration tests; explicit disposable loopback PostgreSQL/PostGIS profile; no browser, live provider, CI/CD, Hetzner, public endpoint, or deployment environment\
**Question or hypothesis:** Can the platform use an authoritative, parameterized PostGIS boundary to reject a structurally well-formed self-intersecting AOI and enforce the approved geographic 25 km² cap before a selection write flow exists?

### Method or change

Wrote a typed positive/finite `AoiAreaLimit` policy test and opt-in PostGIS tests before adding either type or the validator. The integration test fixture loader reads AOIs by ID from `selections.geojson` and `maxAoiAreaKm2` from the committed fixture manifest; this is test data loading, not application configuration binding.

Added a read-only `PostGisAoiValidator`. It accepts only the earlier structurally validated `Wgs84PolygonInput`, serializes internal finite coordinates to invariant WKT, and passes that WKT as a command parameter. The query evaluates `ST_IsValid(geometry, 0)` first, then `ST_Area(geometry::geography)` in square metres only for valid geometry. It returns safe `aoi` error codes, does not expose database validity details, does not call `ST_MakeValid`, and allows database/configuration failures to remain visible rather than labelling them as bad user input.

### Evidence

- Domain policy: [AoiAreaLimit.cs](../../src/DarkVessels.Domain/Selections/AoiAreaLimit.cs)
- PostGIS validator: [PostGisAoiValidator.cs](../../src/DarkVessels.Infrastructure/Selections/PostGisAoiValidator.cs)
- Tests: [AoiAreaLimitTests.cs](../../tests/DarkVessels.Domain.Tests/Selections/AoiAreaLimitTests.cs) and [PostGisAoiValidatorTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Selections/PostGisAoiValidatorTests.cs)
- Test-only fixture adapter: [SpatialFixtureLoader.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Selections/SpatialFixtureLoader.cs)
- Compile-red: the absent `AoiAreaLimit` produced two `CS0246` errors in the focused domain tests; the absent validator/selection namespace produced four missing-type/namespace errors in the integration-test build.
- Intermediate test correction: the first default-mode integration build after implementation exposed one missing domain-namespace import for the result type (`CS0246`); it was corrected before integration evidence was recorded. No behaviour-red result is claimed for this slice.
- Focused policy green run: `6` passed, `0` failed, `0` skipped.
- Complete domain regression suite: `32` passed, `0` failed, `0` skipped.
- Default focused validator run: `0` passed, `0` failed, `4` skipped without the explicit PostGIS environment.
- Opt-in focused PostGIS validator run: `4` passed, `0` failed, `0` skipped.
- Full Infrastructure PostGIS regression category: `10` passed, `0` failed, `0` skipped.
- Downstream compilation: `DarkVessels.Web` built successfully with `0` warnings and `0` errors.
- Post-teardown ordinary Infrastructure suite: `0` passed, `0` failed, `10` explicit PostGIS tests skipped; the disposable container and network were removed.
- AI assistance and independent verification: AI assisted the test-first slice, SQL design, documentation, and independent reviews. The compile-red states, skipped default test run, explicit local PostGIS run, and full PostGIS regression category were independently executed locally.

### Observed result

The approved small fixture AOI was accepted under the manifest's 25 km² bound. The structurally valid bowtie fixture returned only `aoi` / `invalid_geometry` even when supplied an intentionally tiny area limit, proving geometry validation precedes area evaluation. The over-area fixture and the valid small fixture under a deliberately smaller typed limit both returned only `aoi` / `area_exceeds_limit`. The policy rejects zero, negative, `NaN`, and both infinity values.

### Interpretation and limitation

This is evidence for the authoritative topology/geographic-area validation seam and a deliberately bounded local PostGIS integration test. It does **not** prove browser GeoJSON parsing or supported-shape policy, holes/`MultiPolygon` handling, antimeridian or explicit zero-area semantics, application configuration binding, selection persistence, HTTP no-side-effect behaviour, map rendering, offer search, checkout, orders/jobs, migrations, provider behaviour, CI/CD, deployment, or performance. Although the validator performs a read-only query, no selection-write endpoint yet exists to prove that rejected input produces no selection, order, or investigation.

### Impact and next action

`DEV-03` remains in progress. The date, structural-ring, and spatial-topology/area seams are now independently evidenced. Next redesign the current singular persisted collection representation to support the already-approved one-or-both collection request before adding browser GeoJSON translation, map/form submission, and persistence. The disposable PostGIS profile was torn down after final regression/build verification; CI/CD, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-04-01 — Requested collection-set policy and mapping prepared

**Phase/task:** `DEV-03`; partial requested-collection evidence for `AT-SEL-01`, `AT-SEL-02`, and `AT-SEL-03`\
**Specification trace:** `US-01` AC1–AC3; `US-02` AC1; `FR-01`; `FR-02`; `FR-19`; `QR-01`; `QR-02`; `QR-03`; `QR-05`; `QR-09`\
**Thesis theme:** Test-driven development, model-to-fixture traceability, persistence design, and critical reflection\
**Environment:** Clean local temporary checkout of the pushed DarkVessels baseline because the normal workspace was cloud-only; .NET SDK `10.0.402`; xUnit; no browser, live provider, CI/CD, Hetzner, public endpoint, or deployment environment\
**Question or hypothesis:** Can the approved one-or-both Sentinel collection contract be represented as a small domain value, canonicalised from fixture configuration, and prepared for PostgreSQL persistence without changing the separate rule that each offer/order selects one collection?

### Method or change

Wrote tests against absent `AllowedCollections`, `RequestedCollections`, and result types. The initial focused build was compile-red because the policy and result vocabulary did not yet exist. Added a fixture-backed policy that accepts only the manifest's supported IDs, rejects empty, duplicate, unknown, or blank values, and exposes its accepted IDs in canonical order. `RequestedCollections.TryCreate` then returns stable `collections` field codes for missing input, unsupported values, or duplicates and snapshots accepted values so later caller mutation cannot change them.

The persistence entity changed from one scalar collection to a required `string[]` mapped explicitly as PostgreSQL `text[]`. Fixture loaders now obtain the `selection-valid-both` collection set from GeoJSON; the existing detail view labels and renders a plural comma-separated set. The web seed keeps the separate single-collection offer/order rule intact, while one seeded selection carries both requested collections to exercise the intended review rendering when the PostGIS suite can run.

The model uses `EnsureCreatedAsync` in its early local test harness. It cannot migrate a previous scalar column into an array column, so the eventual persistence round trip must use a newly recreated disposable database. No migration was added.

### Evidence

- Domain implementation: [RequestedCollections.cs](../../src/DarkVessels.Domain/Selections/RequestedCollections.cs)
- Domain tests and fixture adapter: [RequestedCollectionsTests.cs](../../tests/DarkVessels.Domain.Tests/Selections/RequestedCollectionsTests.cs) and [CollectionFixtureConfiguration.cs](../../tests/DarkVessels.Domain.Tests/Selections/CollectionFixtureConfiguration.cs)
- Persistence mapping and no-connection model test: [DataSelectionDbContext.cs](../../src/DarkVessels.Infrastructure/Persistence/DataSelectionDbContext.cs) and [DataSelectionModelTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Persistence/DataSelectionModelTests.cs)
- Fixture loader, persistence-round-trip test prepared for `selection-valid-both`, and review rendering: [SpatialFixtureLoader.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Selections/SpatialFixtureLoader.cs), [DataSelectionPersistenceTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Persistence/DataSelectionPersistenceTests.cs), and [Details.cshtml](../../src/DarkVessels.Web/Pages/Selections/Details.cshtml)
- Compile-red: missing `AllowedCollections` and `RequestedCollectionsCreationResult` reported as `CS0246`.
- Test-authoring correction: the first reconstituted `MemberData` rows used an invalid collection-expression shape (`CS9174`); the test data was corrected before behavioural evidence was recorded.
- Domain regression suite: `42` passed, `0` failed, `0` skipped.
- Whole solution build: `0` errors. NuGet vulnerability-data retrieval emitted `NU1900` warnings because the service index was unavailable; package restore itself completed.
- Focused EF Core model test: `1` passed, `0` failed, `0` skipped; it asserts required PostgreSQL `text[]` mapping without a database connection.
- Ordinary Infrastructure regression suite: `1` passed, `0` failed, `10` explicit PostGIS tests skipped.
- Ordinary Web regression suite: `19` passed, `0` failed, `4` explicit PostGIS tests skipped.
- Attempted explicit PostGIS start: not executed against the application because Docker failed before starting the disposable container with a local cached-image blob I/O error. No collection-set database round-trip, Web/PostGIS test, or persistence claim is made from that attempt.
- AI assistance and independent verification: AI assisted the test-first slice and documentation. The compile-red state, domain regression run, full build, model test, and failed pre-test Docker start were independently executed locally.

### Observed result

The domain accepts `sentinel-1` alone and both configured collections supplied in reverse order, returning the canonical sequence `sentinel-1`, `sentinel-2`. It rejects null or empty input with `collections_required`, unsupported or blank values with `collection_not_supported`, and duplicate values with `collection_duplicate`. Invalid collection configuration is rejected before use. The EF Core model reports the required `text[]` column mapping.

### Interpretation and limitation

This is evidence for the collection-cardinality decision at the domain and ORM-model boundary, not for a completed selection feature. It does **not** prove browser collection input, GeoJSON parsing, authenticated selection submission, HTTP validation/no-side-effect behaviour, actual collection-array storage/reload in a fresh PostGIS database, map rendering, offer search, checkout, order creation, lifecycle work, migrations, live Copernicus calls, CI/CD, deployment, or performance. The prior scalar AOI persistence evidence remains historical; it must not be reused as proof that the new array mapping has round-tripped until the local disposable test database is recreated and the focused PostGIS test passes.

### Impact and next action

`DEV-03` remains in progress, but its collection contract no longer requires a redesign before map/form work. Repair or replace the local disposable PostGIS image cache only with an explicit safe maintenance decision, then run the prepared fresh-database collection-set persistence and review tests. After that, proceed with browser GeoJSON translation and the smallest authenticated selection-write flow. CI/CD workflow YAML, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-04-02 — Server-side GeoJSON polygon translation proven

**Phase/task:** `DEV-03`; partial server-input evidence for `AT-SEL-02`\
**Specification trace:** `US-01` AC1–AC2; `FR-01`; `FR-02`; `QR-01`; `QR-02`; `QR-03`; `QR-05`\
**Thesis theme:** Test-driven development, input-boundary design, fixture traceability, and critical reflection\
**Environment:** Clean local temporary checkout of the pushed DarkVessels baseline because the normal workspace was cloud-only; .NET SDK `10.0.402`; xUnit/WebApplicationFactory test project; no database connection, real browser, live provider, CI/CD, Hetzner, public endpoint, or deployment environment\
**Question or hypothesis:** Can a web-layer boundary translate only the approved narrow GeoJSON shape into the previously tested structural WGS84 input, while keeping JSON handling outside the Domain and Infrastructure layers?

### Method or change

Wrote parser tests first against absent `DarkVessels.Web.Selections` types. The focused test build was compile-red. Added `GeoJsonPolygonInputParser`, which accepts one bare GeoJSON geometry object whose type is exactly `Polygon`, has one exterior ring, and has exactly two numeric values per coordinate in GeoJSON longitude/latitude order. It deliberately rejects other geometry types, holes, malformed JSON, absent geometry members, and non-numeric/incorrectly shaped coordinates using safe `aoi` errors. Valid coordinate lists are then passed unchanged to `Wgs84PolygonInput`; its existing structural checks remain the single authority for closure, WGS84 bounds, finiteness, and sufficient distinct vertices.

The test project links the committed GeoJSON fixture and extracts only its geometry object, rather than giving the parser a `Feature` or full `FeatureCollection`. That is the precise future browser contract: Leaflet or another client-side map must submit `layer.toGeoJSON().geometry`, not an arbitrary GeoJSON document.

### Evidence

- Web-boundary implementation: [GeoJsonPolygonInputParser.cs](../../src/DarkVessels.Web/Selections/GeoJsonPolygonInputParser.cs)
- Tests and fixture adapter: [GeoJsonPolygonInputParserTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/GeoJsonPolygonInputParserTests.cs) and [WebSelectionFixtureLoader.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/WebSelectionFixtureLoader.cs)
- Fixture source: [selections.geojson](../../fixtures/v1/selections.geojson)
- Compile-red: missing Web `Selections` namespace, parser, result type (`CS0234`, `CS0246`).
- Focused green run: `7` passed, `0` failed, `0` skipped.
- Complete Web regression suite: `26` passed, `0` failed, `4` explicit PostGIS tests skipped.
- AI assistance and independent verification: AI assisted the test-first slice and independent design review. The compile-red and focused green runs were independently executed locally.

### Observed result

The approved `selection-valid-s1` geometry translated to a `Wgs84PolygonInput` whose first/last coordinate was `10, 56`. `MultiPolygon` and a `Polygon` with an interior ring produced `aoi` / `aoi_unsupported_shape`. Invalid JSON and a non-numeric coordinate produced `aoi` / `aoi_invalid_geojson`. An unclosed single exterior ring reached the domain validator and produced `aoi` / `polygon_not_closed`.

### Interpretation and limitation

This is evidence for a small server-side translation boundary only. It does **not** render a map, execute JavaScript, prove a Leaflet drawing workflow, expose a form, perform authentication/authorisation on submission, bind dates or collections, call PostGIS, persist a selection, prove no-side-effect behaviour, query offers, start checkout, invoke a provider, run CI/CD, deploy, or measure performance. The parser intentionally refuses holes and all non-Polygon shapes; any later scope change must update the specification and tests rather than silently widening the accepted input.

### Impact and next action

`DEV-03` remains in progress. The next safe slice is an authenticated `/selections/new` form that composes this parser with the existing date-range and requested-collection validators, proves invalid POSTs do not invoke persistence, and still defers successful persistence until fresh local PostGIS verification is available. CI/CD workflow YAML, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-04-03 — Composite selection-draft validation proven

**Phase/task:** `DEV-03`; partial validation evidence for `AT-SEL-02` and `AT-SEL-03`\
**Specification trace:** `US-01` AC2; `US-02` AC1; `FR-02`; `QR-01`; `QR-02`; `QR-03`; `QR-05`; `QR-09`\
**Thesis theme:** Test-driven development, deterministic validation composition, quality gates, and critical reflection\
**Environment:** Clean local temporary checkout of the pushed DarkVessels baseline because the normal workspace was cloud-only; .NET SDK `10.0.402`; xUnit/WebApplicationFactory test project; no database connection, browser, live provider, CI/CD, Hetzner, public endpoint, or deployment environment\
**Question or hypothesis:** Can the separate AOI, date, and collection policies be composed at the Web input boundary into one typed draft, returning all applicable safe field-level failures before any future persistence, provider, order, or job action?

### Method or change

Wrote tests against absent draft-validation types. The focused build was compile-red. Added a Web-layer `SelectionDraftValidator` and small `SelectionValidationPolicy`; the policy receives the existing typed date-range limit and allowed-collections policy rather than copying their rules. The validator parses dates only as invariant `yyyy-MM-dd`, invokes the GeoJSON parser, invokes `DateRange`, invokes `RequestedCollections`, and returns either a typed `ValidatedSelectionDraft` or a read-only list of field/code errors.

The first compiling implementation exposed a C# definite-assignment error (`CS0177`) in the date parser when a blank value short-circuited date parsing. Initialising the `out` value resolved the implementation error before behavioural evidence was recorded. Configuration binding, HTTP form binding, persistence, offer discovery, and job creation remain outside this component.

### Evidence

- Implementation: [SelectionDraftValidator.cs](../../src/DarkVessels.Web/Selections/SelectionDraftValidator.cs)
- Tests: [SelectionDraftValidatorTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionDraftValidatorTests.cs)
- Reused boundaries: [GeoJsonPolygonInputParser.cs](../../src/DarkVessels.Web/Selections/GeoJsonPolygonInputParser.cs), [DateRange.cs](../../src/DarkVessels.Domain/Selections/DateRange.cs), and [RequestedCollections.cs](../../src/DarkVessels.Domain/Selections/RequestedCollections.cs)
- Compile-red: absent `SelectionDraftValidator` and `SelectionDraftValidationResult` (`CS0246`).
- Intermediate implementation correction: blank date handling initially produced `CS0177`; corrected before the green test run. No behaviour-red result is claimed.
- Focused green run: `5` passed, `0` failed, `0` skipped.
- Complete Web regression suite: `31` passed, `0` failed, `4` explicit PostGIS tests skipped.
- AI assistance and independent verification: AI assisted the test-first slice and independent design review. The compile-red and focused green runs were independently executed locally.

### Observed result

A fixture AOI, `2024-09-09` through `2024-10-09`, and reverse-ordered `sentinel-2`/`sentinel-1` input yielded a typed draft with canonical `sentinel-1`, `sentinel-2`. A malformed AOI, reversed dates, and an unsupported collection yielded one safe error for each applicable field. A 32-day inclusive range yielded `endDate` / `date_range_exceeds_limit`; a locale-ambiguous date string yielded `startDate` / `date_invalid`; and no collection yielded `collections` / `collections_required`.

### Interpretation and limitation

This is evidence for deterministic composition of existing validation rules in a server-side component. It does **not** prove application-configuration binding, a rendered or submitted form, authenticated ownership, CSRF handling, no-persistence side-effect behaviour over HTTP, topology/area validation, actual selection persistence, a map, offers, checkout, orders/jobs, live-provider calls, CI/CD, deployment, or performance. The fixed policy values in the component test are test inputs, not proof that the production configuration has been bound.

### Impact and next action

`DEV-03` remains in progress. Wire the validator into the existing authenticated new-selection page with a narrow form and a recording/fake persistence seam for invalid POST tests; only after that add the real persistence success path once fresh local PostGIS verification can run. CI/CD workflow YAML, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-04-04 — Authenticated validation-only selection form proven

**Phase/task:** `DEV-03`; partial HTTP validation evidence for `AT-SEL-02`\
**Specification trace:** `US-00` AC2 and AC4; `US-01` AC2; `FR-02`; `FR-18`; `QR-01`; `QR-02`; `QR-03`; `QR-05`; `QR-12`; `QR-14`\
**Thesis theme:** Test-driven development, authenticated input validation, safe incremental delivery, and critical reflection\
**Environment:** Clean local temporary checkout of the pushed DarkVessels baseline because the normal workspace was cloud-only; .NET SDK `10.0.402`; `WebApplicationFactory` with fixture Identity on in-memory SQLite and an intentionally unusable data-selection connection; no PostGIS container, browser, live provider, CI/CD, Hetzner, public endpoint, or deployment environment\
**Question or hypothesis:** Can the authenticated new-selection route expose an antiforgery-protected form that validates a complete draft and returns only safe field-level feedback, while transparently avoiding an unimplemented persistence path?

### Method or change

Wrote authenticated POST tests before adding the form. Initially the existing new-selection page had no form, so it supplied no antiforgery token and both tests were behaviour-red. Added explicit `SelectionValidation` policy registration in the Web composition root, providing the configured inclusive day limit and allowed collection IDs to the existing draft validator. The fixture Web host binds the approved test values through in-memory configuration.

The existing Buyer/Maritime-Analyst-only page now contains a narrow POST form with antiforgery protection, dates, requested collection checkboxes, and a temporary GeoJSON textarea. `OnPostValidate` derives the trusted user context first, invokes only `SelectionDraftValidator`, places safe display messages in model state, and returns the page. On a valid draft it renders an explicit message that the draft has not been saved. There is deliberately no persistence service, database query, offer search, order, or job invocation in this handler. The textarea is temporary test/development scaffolding; it states that an interactive map will replace it.

### Evidence

- Form handler and input model: [New.cshtml.cs](../../src/DarkVessels.Web/Pages/Selections/New.cshtml.cs)
- Form markup: [New.cshtml](../../src/DarkVessels.Web/Pages/Selections/New.cshtml)
- Composition/configuration binding: [Program.cs](../../src/DarkVessels.Web/Program.cs) and [DarkVesselsWebFactory.cs](../../tests/DarkVessels.Web.IntegrationTests/Authentication/DarkVesselsWebFactory.cs)
- HTTP tests: [SelectionDraftFormTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionDraftFormTests.cs)
- Behaviour-red: `2` failed and `0` passed because the earlier page had no form/antiforgery token.
- Focused green run: `2` passed, `0` failed, `0` skipped.
- Complete Web regression suite: `33` passed, `0` failed, `4` explicit PostGIS tests skipped.
- Whole solution build: `0` errors. NuGet vulnerability-data retrieval emitted `NU1900` warnings because the service index was unavailable.
- AI assistance and independent verification: AI assisted the test-first slice and independent design review. The behaviour-red state, focused green run, and Web regression suite were independently executed locally.

### Observed result

After fixture Buyer A signed in, an invalid POST containing malformed AOI text, reversed dates, and an unsupported collection returned `200` with three safe field messages and no redirect to a selection review route. A valid fixture-AOI POST with both collections returned `200` and the exact statement that the draft is valid and has not been saved yet. The test host's data-selection connection deliberately points to an unavailable local port; the successful validation responses therefore did not depend on a data-selection connection.

### Interpretation and limitation

This is evidence for an authorised, antiforgery-protected **validation-only** form. It does **not** prove durable no-side-effect behaviour against a real database, actual selection creation, ownership persistence, PostGIS topology/area invocation from HTTP, a real browser, an interactive map/drawing tool, production configuration, offers, checkout, orders/jobs, live-provider calls, CI/CD, deployment, or performance. The successful message is deliberately not a claim that a selection exists. The temporary raw GeoJSON field is not the final UX and must be replaced by a map control that submits the same narrow geometry contract.

### Impact and next action

`DEV-03` remains in progress. Add a recording persistence seam to prove the invalid handler calls no creation path, then implement the durable success path and real map only after the fresh local PostGIS profile can be safely run. CI/CD workflow YAML, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-04-05 — Click-to-GeoJSON Leaflet map smoke-tested

**Phase/task:** `DEV-03`; partial map-input evidence for `AT-SEL-01` and `AT-SEL-02`\
**Specification trace:** `US-01` AC1–AC3; `FR-01`; `FR-02`; `FR-19`; `QR-01`; `QR-03`; `QR-05`; `QR-11`\
**Thesis theme:** Incremental UI integration, test-first development, fixture-mode demonstration, and critical reflection\
**Environment:** Clean local temporary checkout of the pushed DarkVessels baseline; .NET SDK `10.0.402`; temporary localhost-only Kestrel host; fixture Identity backed by a disposable local SQLite file; browser smoke test; no PostGIS connection, live Copernicus request, order/job, CI/CD, Hetzner, public endpoint, or deployment environment\
**Question or hypothesis:** Can a minimal interactive map create the exact bare GeoJSON Polygon contract already validated on the server, while keeping the feature visibly fixture/demo-safe and without claiming a selection was persisted?

### Method or change

Wrote an authenticated Web contract test first requiring the new-selection page to render map/undo/clear identifiers, include Leaflet 1.9.4, and serve the local map script. It was behaviour-red because the page did not yet contain a map. Added a small Leaflet 1.9.4 integration using the official CDN integrity hashes and a local `wwwroot` script served by `UseStaticFiles`.

The map starts over Denmark and uses an attributed OpenStreetMap base layer. Clicks append WGS84 vertex pairs; after three points, the client displays a simple polygon and writes one closed GeoJSON `Polygon` geometry to the existing draft field in `[longitude, latitude]` order. Undo removes the newest point; Clear resets the AOI. A raw GeoJSON textarea remains as a no-JavaScript/unavailable-map fallback. If previously submitted GeoJSON is malformed, the fallback remains visible instead of silently replacing it. The UI still labels the submit action as validation-only and explicitly says that a valid draft is not saved.

The Leaflet/OSM base map is a visual context only: it neither calls Copernicus nor represents satellite imagery. Browser map tiles are third-party network resources; default .NET test runs do not execute browser JavaScript or fetch them. The Leaflet setup follows the [official 1.9.4 installation guidance](https://leafletjs.com/download.html) and the official [quick-start guidance](https://leafletjs.com/examples-v1/quick-start/).

### Evidence

- Map markup and fallback: [New.cshtml](../../src/DarkVessels.Web/Pages/Selections/New.cshtml)
- Client-side click/undo/clear and GeoJSON serialization: [selection-map.js](../../src/DarkVessels.Web/wwwroot/js/selection-map.js)
- Static-file composition: [Program.cs](../../src/DarkVessels.Web/Program.cs)
- Contract test: [SelectionDraftFormTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionDraftFormTests.cs)
- Behaviour-red: the map-page contract test failed because `selection-map` was absent.
- Focused green run: `1` passed, `0` failed, `0` skipped.
- Complete Web regression suite: `34` passed, `0` failed, `4` explicit PostGIS tests skipped.
- Manual local smoke test: logged in as fixture Buyer A, clicked three map points, selected both configured collections, entered valid dates, and received the validation-only success message. The browser read the generated field as `{"type":"Polygon","coordinates":[[[9.316406,55.955543],[9.733887,55.955543],[9.536133,55.73349],[9.316406,55.955543]]]}`.
- AI assistance and independent verification: AI assisted implementation and independent design review. The red state, green contract test, Web regression suite, and local browser smoke test were independently executed locally.

### Observed result

The local map displayed Denmark and the clicked three-point polygon. Its map-generated GeoJSON passed the existing server validator together with `2024-09-09` through `2024-10-09` and both requested collections. The returned page retained the polygon and showed: “The draft is valid and has not been saved yet.” This confirms the map-to-server-input contract but not durable creation.

### Interpretation and limitation

This is an initial interactive-map proof, not full map acceptance. It has no automated real-browser/JavaScript test, vertex drag editing, arbitrary-shape support, geocoding, location permission, imagery overlay, result map, or accessibility review. It uses public Leaflet CDN and OpenStreetMap tiles only for the local visual context; a deployment-ready asset/tile-provider policy is intentionally later work. It does **not** prove authentication beyond the existing fixture session, durable no-side-effect behaviour, PostGIS topology/area validation through the HTTP path, selection persistence, ownership storage, offers, checkout, orders/jobs, Copernicus, CI/CD, deployment, or performance. The simple triangle drawn in the smoke test is a UI demonstration, not a geographic analysis or a satellite-data request.

### Impact and next action

`DEV-03` remains in progress. Keep the current map contract stable, then introduce the durable creation service and prove that invalid submissions do not invoke it; run the actual success path only when the fresh local PostGIS test profile can be safely restored. Add browser automation and map accessibility/editing hardening after the core creation path works. CI/CD workflow YAML, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-04-06 — Authenticated selection-creation boundary implemented and HTTP-tested

**Phase/task:** `DEV-03`; partial `AT-SEL-01`/`AT-SEL-02`/`AT-SEL-03` evidence\
**Specification trace:** `US-00` AC4; `US-01` AC1–AC2; `US-02` AC1; `FR-01`; `FR-02`; `FR-18`; `FR-19`; `QR-01`; `QR-02`; `QR-03`; `QR-05`; `QR-09`; `QR-12`; `QR-14`\
**Thesis theme:** Test-driven development, trusted ownership, layered integration testing, configuration consistency, and critical reflection\
**Environment:** Clean local temporary checkout of the pushed DarkVessels baseline because the normal workspace was cloud-only; .NET SDK `10.0.402`; xUnit/WebApplicationFactory; fixture Identity on in-memory SQLite; recording write-service double for ordinary Web tests; no running PostGIS profile, browser automation, live provider, CI/CD, Hetzner, public endpoint, or deployment environment\
**Question or hypothesis:** Can a valid authenticated map-selection form invoke one narrow write boundary using only server-derived ownership and typed validated values, while invalid posts prove no write-boundary call before the real PostGIS profile is available?

### Method or change

Wrote the HTTP tests first. The new recording test host referenced intentionally absent `IDataSelectionCreationService`, `SelectionCreationRequest`, and `SelectionCreationResult` types, producing a compile-red state. The production port was then placed in Infrastructure rather than accepting the Web-layer `ValidatedSelectionDraft`, avoiding an Infrastructure-to-Web dependency. Its request contains only `RequestingUser`, `Wgs84PolygonInput`, `DateRange`, and `RequestedCollections`.

`DataSelectionCreationService` rejects an unexpected non-customer role, calls the existing authoritative `PostGisAoiValidator` before any `DbContext` write, converts the validated WGS84 ring to an SRID-4326 polygon, derives `OwnerUserId` and `OrganisationId` only from `RequestingUser`, stores a copied canonical collection array, and returns either the new ID or a safe spatial field/code error. The Web composition root now binds the approved `RequestBounds:MaxAoiAreaKm2` setting to `AoiAreaLimit`, resolving the previous configuration-name gap for the area boundary.

The `Create` POST handler creates the trusted requester context, performs the existing draft validation first, calls the write service only for a valid draft, maps safe spatial rejection codes back to the AOI field, and redirects to `/selections/{id}` only on a successful result. Ordinary HTTP tests replace the real service with a recording double. Separate opt-in Web/PostGIS scenarios were written for successful persistence, self-intersection rejection, and configured-area rejection; they remain skipped until the disposable local database profile can safely run.

### Evidence

- Infrastructure port and implementation: [DataSelectionCreationService.cs](../../src/DarkVessels.Infrastructure/Selections/DataSelectionCreationService.cs)
- Web handler and composition: [New.cshtml.cs](../../src/DarkVessels.Web/Pages/Selections/New.cshtml.cs), [New.cshtml](../../src/DarkVessels.Web/Pages/Selections/New.cshtml), and [Program.cs](../../src/DarkVessels.Web/Program.cs)
- Ordinary HTTP seam/tests: [SelectionCreationWebFactory.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionCreationWebFactory.cs) and [SelectionDraftFormTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionDraftFormTests.cs)
- Opt-in database scenarios: [SelectionCreationPostGisTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionCreationPostGisTests.cs) and [PostGisSelectionWebFactory.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/PostGisSelectionWebFactory.cs)
- Compile-red: seven `CS0246` missing-type errors from the new test double/contract before the service existed.
- Implementation correction: the first compiling test run exposed one missing `SelectionCreationResult` test import (`CS0103`); it was corrected before behavioural evidence was recorded.
- Focused ordinary Web green run: `4` passed, `0` failed, `0` skipped.
- Complete ordinary Web regression suite: `35` passed, `0` failed, `7` explicit PostGIS tests skipped.
- Whole-solution regression: Domain `42` passed; Infrastructure `1` passed and `10` explicit PostGIS tests skipped; Web `35` passed and `7` explicit PostGIS tests skipped. NuGet vulnerability-data retrieval emitted `NU1900` warnings because the package-service index was unavailable; package restore itself was not required for this run.
- AI assistance and independent verification: AI assisted the test-first slice and design review. The compile-red state, focused/default regression runs, and documentation review were independently executed locally.

### Observed result

An invalid authenticated post containing malformed AOI text, reversed dates, and an unsupported collection returned safe field messages and recorded zero creation-service calls. Valid Buyer A and Analyst A posts each made one call containing the server-derived user ID, `org-alpha`, their respective role, canonical collection ordering, and the typed inclusive date range; the HTTP response redirected to the returned review identifier. No owner, organisation, or role field is bound from the form.

### Interpretation and limitation

This proves the ordinary HTTP control-flow and trusted-identity boundary, not a real database write. The concrete service compiles, is registered in the application, and has explicit PostGIS scenarios, but no new PostGIS creation/no-write result is claimed while the local disposable profile cannot start. The recording double proves the handler does not call its write boundary for invalid form input; it cannot prove the database remains unchanged. The current selection entity also does not yet persist the required active source-policy snapshot, and the review route still lacks AOI map rendering. This is not browser automation, accessibility evidence, a source-policy/provider test, offer discovery, checkout, order/job creation, Copernicus acquisition, CI/CD, deployment, or performance evidence.

### Impact and next action

`DEV-03` remains in progress. Restore the disposable PostGIS profile only through an explicit safe local-maintenance decision, then execute the prepared fresh-database creation, no-write, collection-array, and review tests. Complete the source-policy snapshot and review-map portions before treating `AT-SEL-01` or `FR-01` as complete; then move to deterministic fixture offers. CI/CD workflow YAML, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-04-07 — Fixture-only source-policy snapshot bounded and model-mapped

**Phase/task:** `DEV-03`; partial `AT-SEL-01`, `AT-FIX-02`, and configuration-safety evidence\
**Specification trace:** `US-01` AC1; `US-03` AC2; `US-04` AC5; `FR-01`; `FR-05`; `FR-10`; `FR-15`; `QR-03`; `QR-05`; `QR-06`\
**Thesis theme:** Shift-left configuration safety, fixture-mode scope control, persistence-model evidence, and critical reflection\
**Environment:** Clean local temporary checkout of the pushed DarkVessels baseline because the normal workspace was cloud-only; .NET SDK `10.0.402`; xUnit domain, no-connection EF Core model, and ordinary Web tests; no running PostGIS profile, live provider, live credentials, browser automation, CI/CD, Hetzner, public endpoint, or deployment environment\
**Question or hypothesis:** Can the active source policy be captured server-side with each new selection while preventing an accidental live-Copernicus configuration before a bounded live adapter exists?

### Method or change

Wrote the policy tests first against an absent `DarkVessels.Domain.Sources` namespace. Added an immutable `SourcePolicySnapshot` that accepts only `fixture` (case-insensitively in configuration) with `LiveEnabled=false`, canonicalises the persisted value to lowercase `fixture`, and rejects missing, unknown, live, or live-enabled settings. The Web composition root now binds `SourcePolicy:Mode` and `SourcePolicy:LiveEnabled` once at startup; the fixture Web host supplies `Fixture`/`false` explicitly.

The creation service receives the snapshot as a dependency rather than accepting source mode from the browser, and copies its canonical value into the new `PersistedDataSelection`. The persistence model now requires `SourceMode` with a maximum length of 32, existing PostGIS seed/persistence/creation scenarios name the expected `fixture` value, and the selection-review markup includes that safe label. No provider adapter, browser control, or live configuration path was introduced.

### Evidence

- Domain policy and tests: [SourcePolicySnapshot.cs](../../src/DarkVessels.Domain/Sources/SourcePolicySnapshot.cs) and [SourcePolicySnapshotTests.cs](../../tests/DarkVessels.Domain.Tests/Sources/SourcePolicySnapshotTests.cs)
- Composition and durable snapshot write: [Program.cs](../../src/DarkVessels.Web/Program.cs) and [DataSelectionCreationService.cs](../../src/DarkVessels.Infrastructure/Selections/DataSelectionCreationService.cs)
- Persistence mapping and review output: [DataSelectionDbContext.cs](../../src/DarkVessels.Infrastructure/Persistence/DataSelectionDbContext.cs), [DataSelectionModelTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Persistence/DataSelectionModelTests.cs), and [Details.cshtml](../../src/DarkVessels.Web/Pages/Selections/Details.cshtml)
- Extended opt-in scenarios: [DataSelectionPersistenceTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Persistence/DataSelectionPersistenceTests.cs), [SelectionCreationPostGisTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionCreationPostGisTests.cs), and [SelectionDetailsAccessTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionDetailsAccessTests.cs)
- Compile-red: missing `DarkVessels.Domain.Sources` namespace (`CS0234`) before the policy type existed.
- Focused domain green run: `6` passed, `0` failed, `0` skipped.
- Focused no-connection EF model green run: `2` passed, `0` failed, `0` skipped.
- Whole-solution regression: Domain `48` passed; Infrastructure `2` passed and `10` explicit PostGIS tests skipped; Web `35` passed and `7` explicit PostGIS tests skipped. NuGet vulnerability-data retrieval emitted `NU1900` warnings because the package-service index was unavailable; package restore itself was not required for this run.
- AI assistance and independent verification: AI assisted the test-first slice and design review. The compile-red state, focused green runs, complete ordinary regression suite, and documentation review were independently executed locally.

### Observed result

The application test host starts only with the fixture configuration and the domain policy emits the canonical persisted value `fixture`. Blank, unsupported, and live mode values, plus a live-enabled fixture setting, fail policy construction before a request can create a selection. The EF Core model exposes `SourceMode` as a required, 32-character bounded value. Existing review and new creation PostGIS tests now state that a persisted selection must retain `fixture`, but those scenarios were skipped rather than executed.

### Interpretation and limitation

This is configuration and model-boundary evidence, not proof that a source-mode value has stored and reloaded in PostgreSQL. The source snapshot is intentionally narrower than the future provider policy: it has no live adapter, credential binding, availability status, offer routing, Copernicus contact, or provider-health behaviour. The ordinary Web creation tests use a recording write service and therefore do not inspect a persisted snapshot. The expanded PostGIS scenarios require a fresh disposable local database; they remain unexecuted while the local image cache/profile is unavailable. No CI/CD, deployment, Hetzner, performance, or real imagery claim follows from this slice.

### Impact and next action

`DEV-03` remains in progress, but its current creation boundary now includes a server-controlled fixture source-policy snapshot. Restore the local PostGIS profile only through an explicit safe maintenance decision, then execute the prepared source-mode/collection persistence and HTTP creation/no-write scenarios. Add the selection-review map before treating `AT-SEL-01` as complete; then move to deterministic fixture offers. CI/CD workflow YAML, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-05-01 — Authorised read-only selection-review map contract implemented

**Phase/task:** `DEV-03`; partial `AT-SEL-01` and `AT-AUTH-03`/`AT-AUTH-04` evidence\
**Specification trace:** `US-01` AC1 and AC3; `FR-01`; `FR-18`; `FR-19`; `QR-01`; `QR-03`; `QR-05`; `QR-11`; `QR-12`; `QR-14`\
**Thesis theme:** Test-driven UI integration, secure resource rendering, narrow data contracts, and critical reflection\
**Environment:** Clean local temporary checkout of the pushed DarkVessels baseline because the normal workspace was cloud-only; .NET SDK `10.0.402`; xUnit/WebApplicationFactory with fixture Identity and a recording selection-read boundary; no PostGIS profile, browser automation, live provider, CI/CD, Hetzner, public endpoint, or deployment environment\
**Question or hypothesis:** Can an authorised selection-review page display its saved AOI through a small read-only map contract without adding a selection-ID data endpoint, leaking ownership metadata, or turning the review map into an editor?

### Method or change

Wrote serializer and authorised-page tests first. The test host referred to absent `IDataSelectionReadService` and `SelectionReviewAoiGeoJsonSerializer` types, producing a compile-red state. Added a narrow read-service interface implemented by the existing production filter, so an ordinary Web test can inject a recording double without changing the real PostGIS ownership query.

The Details handler still derives `RequestingUser` from trusted session claims and calls `FindVisibleAsync` before serialising any AOI. The Web-layer serializer accepts only a non-empty, topologically valid SRID-4326 `Polygon` with no interior rings, a closed exterior ring, at least three distinct finite/in-range WGS84 vertices, and emits one bare numeric GeoJSON `Polygon` in longitude/latitude order. Unsupported stored geometry returns an unavailable result; the page then renders a safe message instead of raw coordinates or a thrown database detail.

For an authorised, renderable selection, the Razor page puts only the serializer's GeoJSON in an HTML-encoded `data-aoi-geojson` attribute. A separate local review-map script parses it, creates a non-editable Leaflet polygon, fits the bounds, disables map interactions, and provides an adjacent labelled read-only status/description. It does not accept a selection ID, create a data endpoint, register click/drawing handlers, call Copernicus, or expose owner/organisation identifiers.

### Evidence

- Read boundary: [DataSelectionReadService.cs](../../src/DarkVessels.Infrastructure/Access/DataSelectionReadService.cs) and [Details.cshtml.cs](../../src/DarkVessels.Web/Pages/Selections/Details.cshtml.cs)
- Narrow serializer and review map: [SelectionReviewAoiGeoJsonSerializer.cs](../../src/DarkVessels.Web/Selections/SelectionReviewAoiGeoJsonSerializer.cs), [Details.cshtml](../../src/DarkVessels.Web/Pages/Selections/Details.cshtml), and [selection-review-map.js](../../src/DarkVessels.Web/wwwroot/js/selection-review-map.js)
- Ordinary tests/double: [SelectionReviewAoiGeoJsonSerializerTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionReviewAoiGeoJsonSerializerTests.cs), [SelectionReviewWebFactory.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionReviewWebFactory.cs), and [SelectionReviewMapTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionReviewMapTests.cs)
- Extended opt-in access scenarios: [SelectionDetailsAccessTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionDetailsAccessTests.cs)
- Compile-red: missing read-service interface and serializer (`CS0246`) before implementation.
- Focused ordinary Web green run: `5` passed, `0` failed, `0` skipped.
- Refinement red/green: a self-intersecting stored polygon first produced a renderable result (`1` failed, `3` passed); after a fail-closed topology check, the focused serializer suite passed `4`/`0`/`0`.
- Complete ordinary Web regression suite: `41` passed, `0` failed, `7` explicit PostGIS tests skipped.
- Whole-solution regression: Domain `48` passed; Infrastructure `2` passed and `10` explicit PostGIS tests skipped; Web `41` passed and `7` explicit PostGIS tests skipped. NuGet vulnerability-data retrieval emitted `NU1900` warnings because the package-service index was unavailable; package restore itself was not required for this run.
- AI assistance and independent verification: AI assisted the test-first slice and two independent design/security reviews. The compile-red state, focused/default Web regression runs, and documentation review were independently executed locally.

### Observed result

For a trusted Buyer A context and a visible fixture selection, the page returned `200`, emitted one `Polygon` whose first coordinate was `[10, 56]`, served the local review-map script, and required `fitBounds` without a click handler. The page body did not contain the fixture owner or organisation IDs. When the recording read boundary supplied a polygon with SRID `3857`, the route still returned its safe review details but omitted map data and showed the safe unavailable message. Existing opt-in tests now require an owned/same-organisation persisted route to contain the map contract and unknown/unowned `404` responses to contain neither map container nor AOI data.

### Interpretation and limitation

This is an ordinary HTTP and serializer contract, not a real-browser/JavaScript execution result or a new PostGIS access result. The recording read service proves the handler receives a trusted requester and can render the map contract; it does not replace the production ownership filter as evidence. The existing real PostGIS filter tests remain the evidence for the filter itself, and the expanded map assertions are skipped until the local disposable profile is restored. Leaflet CDN and OpenStreetMap tiles are public browser resources, but default tests do not fetch them. The read-only controls and labels are design/markup evidence only, not a full accessibility audit. This is not a result map, satellite imagery, vessel detection, Copernicus acquisition, offer/checkout/order work, CI/CD, deployment, or performance evidence.

### Impact and next action

`DEV-03` remains in progress. The input and review map contracts now exist, but the fresh PostGIS profile must be restored through an explicit safe local-maintenance decision before actual selection creation, no-write, collection/source-mode round-trip, and persisted-map-route scenarios can run. Browser automation and accessibility hardening remain later quality work. Once the real database evidence is collected, proceed to deterministic fixture offers; CI/CD workflow YAML, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-05-02 — Review-map fallback and client geometry guard hardened

**Phase/task:** `DEV-03`; partial accessibility/rendering-boundary evidence for `AT-SEL-01`\
**Specification trace:** `US-01` AC1 and AC3; `FR-01`; `FR-02`; `FR-19`; `QR-01`; `QR-03`; `QR-05`; `QR-11`\
**Thesis theme:** Test-driven quality improvement, defensive client rendering, accessibility limitation tracking, and critical reflection\
**Environment:** Clean local temporary checkout of the pushed DarkVessels baseline; .NET SDK `10.0.402`; xUnit/WebApplicationFactory and Node syntax check; no PostGIS profile, browser automation, live provider, CI/CD, Hetzner, public endpoint, or deployment environment\
**Question or hypothesis:** Can the authorised review-map contract avoid a misleading permanent loading message when JavaScript is unavailable and reject malformed numeric geometry defensively before calling Leaflet, without expanding the platform or claiming a browser test?

### Method or change

Wrote two ordinary Web contract expectations first. One required the initial review page to state that JavaScript is required and prohibited a static “Loading selected area map” message. The other required the served local script to retain numeric WGS84 longitude/latitude guards and a three-distinct-vertex check. They were behaviour-red: the focused suite reported two failures and one passing test because the existing markup permanently said “Loading” and the script lacked WGS84-range and distinct-vertex checks.

The Razor page now supplies a static plain-language fallback that leaves dates and collections reviewable below the map. Once the client script confirms that the map, status element, and Leaflet are available, it changes the status to the active loading message. Before constructing a Leaflet polygon, the script now independently requires finite WGS84 coordinate ranges and three distinct non-closing vertices, in addition to its existing ring-length and closure checks. This mirrors only the narrow rendering preconditions already enforced by the server serializer; the server remains authoritative for persisted geometry, ownership, and access control.

### Evidence

- Review-map fallback and client guard: [Details.cshtml](../../src/DarkVessels.Web/Pages/Selections/Details.cshtml) and [selection-review-map.js](../../src/DarkVessels.Web/wwwroot/js/selection-review-map.js)
- Test-first HTTP/static-script contract: [SelectionReviewMapTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionReviewMapTests.cs)
- Behaviour-red: `2` failed, `1` passed because the static fallback and client-side WGS84/distinct-vertex guards did not yet exist.
- Focused green run: `3` passed, `0` failed, `0` skipped.
- JavaScript syntax check: `node --check src/DarkVessels.Web/wwwroot/js/selection-review-map.js` completed successfully.
- Whole-solution regression: Domain `48` passed; Infrastructure `2` passed and `10` explicit PostGIS tests skipped; Web `42` passed and `7` explicit PostGIS tests skipped. NuGet vulnerability-data retrieval emitted `NU1900` warnings because the package-service index was unavailable; package restore itself was not required for this run.
- AI assistance and local verification: AI assisted the test-first slice and a separate code review. The red state, focused green run, syntax check, full regression suite, and documentation review were executed locally.

### Observed result

The initial authorised review-page response now says that JavaScript is required to display the map rather than asserting that loading is in progress. The review details remain present independently of the client map. The local script sets the active loading status only after its dependencies are available and contains guards for WGS84 longitude/latitude limits plus at least three distinct exterior vertices before calling Leaflet.

### Interpretation and limitation

This is markup and static client-script contract evidence, not a real-browser, screen-reader, keyboard, or JavaScript-execution result. The test does not simulate disabled JavaScript; it verifies that the server-rendered fallback is accurate and that the delivered script retains the defensive guards. It does not replace the server-side geometry serializer, the persisted ownership filter, a fresh PostGIS test, or a full accessibility audit. No map tile, Copernicus, live network, order, worker, CI/CD, deployment, or performance behaviour was exercised.

### Impact and next action

`DEV-03` remains in progress. The next required evidence is still the prepared fresh-PostGIS creation/no-write/round-trip/map-route suite, which requires an explicit owner-approved local-maintenance decision for the unavailable disposable profile. Real browser automation and accessibility evaluation also remain outstanding. `DEV-04` stays blocked until those `DEV-03` dependencies are resolved; CI/CD workflow YAML, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-09-01 — Fresh PostGIS selection creation and review-route evidence completed

**Phase/task:** `DEV-03`; new partial execution evidence for `AT-SEL-01`, `AT-SEL-02`, `AT-SEL-03`, `AT-AUTH-03`, and `AT-AUTH-04`\
**Specification trace:** `US-00` AC3–AC5; `US-01` AC1–AC3; `US-02` AC1; `FR-01`; `FR-02`; `FR-18`; `FR-19`; `QR-01`; `QR-02`; `QR-03`; `QR-05`; `QR-09`; `QR-12`; `QR-14`\
**Thesis theme:** Reproducible local integration evidence, test correction from observed failure, trusted ownership, and critical reflection\
**Environment:** Fresh disposable clone of pushed `main`; .NET SDK `10.0.402`; Colima Docker VM on Apple Silicon with the documented `linux/amd64` PostGIS test image; loopback-only disposable PostGIS profile; sequential xUnit Infrastructure and Web suites; no CI/CD, Hetzner, public endpoint, live provider, or deployment environment\
**Question or hypothesis:** Do the prepared current-model PostGIS tests prove the actual selection write/no-write, collection/source-mode round trip, and persisted review-route behaviours that ordinary recording-service tests cannot establish?

### Method or change

The existing local PostGIS cache first reported an input/output error for the exact test-image metadata. There were no running containers. A normal Colima VM restart repaired the cache; no volume or existing database was removed. The profile then started only its documented loopback test service, and the Infrastructure and Web suites ran sequentially against the dedicated disposable database before the container and network were removed without a volume deletion.

The first Infrastructure execution reported `9` passing and `1` failing test. The failure expected longitude `10` after persisting `selection-valid-both`, but that versioned fixture actually begins at longitude `10.02`. The observed database value matched the fixture; this was a stale test expectation, not a geometry mutation or production defect. The assertion now derives its expected first coordinate from the already loaded fixture (`polygon.Positions[0]`) and retains the SRID and topological-equivalence assertions. No production code changed.

### Evidence

- Fresh persistence round-trip correction: [DataSelectionPersistenceTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Persistence/DataSelectionPersistenceTests.cs)
- Spatial/no-write coverage: [PostGisAoiValidatorTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Selections/PostGisAoiValidatorTests.cs) and [SelectionCreationPostGisTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionCreationPostGisTests.cs)
- Persisted access/review-route coverage: [PersistedDataSelectionAccessTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Access/PersistedDataSelectionAccessTests.cs) and [SelectionDetailsAccessTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionDetailsAccessTests.cs)
- Intentional test correction: initial Infrastructure PostGIS run `9` passed and `1` failed; corrected run `10` passed, `0` failed, `0` skipped.
- Web PostGIS run: `7` passed, `0` failed, `0` skipped.
- Default offline regression after the correction: Domain `48` passed; Infrastructure `2` passed and `10` explicit PostGIS tests skipped; Web `42` passed and `7` explicit PostGIS tests skipped.
- The first SDK invocation created an untrusted local HTTPS development certificate. It was not trusted, used for hosting, committed, or treated as deployment evidence.
- AI assistance and local verification: AI assisted the evidence run and separate read-only reviews. The failure, correction, sequential database runs, default regression, and documentation review were executed locally.

### Observed result

The fresh database persisted and reloaded the current AOI, owner, organisation, dates, required ordered collection array, and canonical fixture source mode. A valid authenticated Buyer submission stored server-derived ownership and redirected to the persisted review route. Self-intersecting and oversized AOIs returned safe validation responses without adding a selection. Buyer-own and same-organisation Analyst reads returned the authorised persisted review/map HTML contract, while unowned, cross-organisation, and unknown IDs returned safe non-disclosing `404` responses.

### Interpretation and limitation

This establishes current-model local PostGIS and HTTP test-host evidence; it replaces neither real-browser/JavaScript execution nor an accessibility or screen-reader result. The disposable schema still uses `EnsureCreatedAsync`, not migrations. It does not prove all date/collection/result-size bounds, a hosted worker, concurrent claiming, offers, checkout, orders/results, live Copernicus, CI/CD, deployment, Hetzner operation, or performance. The container profile was local-only and is not a deployment topology.

### Impact and next action

`DEV-03` remains in progress; its remaining planned evidence is browser automation/accessibility evaluation of the map selection/review flow. Its fresh database creation, no-write, collection/source-mode, access, and review-route evidence is now complete. `DEV-04` remains blocked by the approved dependency until that remaining `DEV-03` evidence is addressed. CI/CD workflow YAML, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-09-02 — Keyboard-operable AOI input retained beside the map

**Phase/task:** `DEV-03`; partial accessibility-contract evidence for `AT-SEL-01` and `AT-SEL-02`\
**Specification trace:** `US-01` AC1–AC3; `FR-01`; `FR-02`; `FR-19`; `QR-01`; `QR-03`; `QR-05`; `QR-11`\
**Thesis theme:** Test-driven accessibility improvement, progressive enhancement, and critical reflection\
**Environment:** Fresh disposable local clone; .NET SDK `10.0.402`; xUnit/WebApplicationFactory; Node JavaScript syntax check; no PostGIS profile, browser automation, assistive-technology session, live provider, CI/CD, Hetzner, public endpoint, or deployment environment\
**Question or hypothesis:** Can a keyboard-only user retain a practical server-validated way to define an AOI when the pointer-oriented Leaflet map is available, without introducing a separate client-side source of truth?

### Method or change

The new-selection page previously hid its GeoJSON textarea after Leaflet initialised. A failing HTTP markup/script contract first required linked map instructions/status, a labelled keyboard GeoJSON alternative, and no script reference capable of hiding that alternative. The focused test was red with `1` failed and `3` passed. The textarea now remains visible, is labelled as the keyboard alternative, and explicitly shares the same GeoJSON submission contract as the map. The map receives a descriptive relationship to nearby instructions/status; the server remains authoritative for all geometry validation.

A second focused red assertion (`1` failed and `3` passed) required the pointer-only Undo and Clear controls to be disabled in the static no-JavaScript page. The controls now start disabled and the existing map script enables them only after a map vertex exists.

### Evidence

- Accessible input/map markup: [New.cshtml](../../src/DarkVessels.Web/Pages/Selections/New.cshtml)
- Map progressive-enhancement behaviour: [selection-map.js](../../src/DarkVessels.Web/wwwroot/js/selection-map.js)
- Test-first markup/script contract: [SelectionDraftFormTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionDraftFormTests.cs)
- Initial focused red: `1` failed, `3` passed because linked instructions, the persistent keyboard alternative, and the no-hiding contract did not yet exist.
- Button-state red: `1` failed, `3` passed because the static controls were initially enabled.
- Final focused green run: `4` passed, `0` failed, `0` skipped.
- JavaScript syntax check: `node --check src/DarkVessels.Web/wwwroot/js/selection-map.js` completed successfully.
- Default offline regression: Domain `48` passed; Infrastructure `2` passed and `10` explicit PostGIS tests skipped; Web `42` passed and `7` explicit PostGIS tests skipped.

### Observed result

The server-rendered form presents both the pointer map and a labelled GeoJSON textarea. The map description directs keyboard users to the alternative field, and its status text does not require a pointer-only workflow. If JavaScript is unavailable, the textarea stays usable while Undo/Clear are correctly disabled. If Leaflet loads, the map can populate the same textarea with its closed WGS84 GeoJSON Polygon; manually entered GeoJSON remains subject to the existing server-side parser and validation on submission.

### Interpretation and limitation

This is an ordinary HTTP and static-script contract, not a browser keyboard-navigation, screen-reader, or JavaScript-execution result. It does not prove focus order, Leaflet accessibility, map-tile availability, contrast, mobile interaction, or whether manually edited text synchronises back into the visual polygon before submission. It does not alter the durable PostGIS evidence, Copernicus boundary, offer/checkout scope, CI/CD, deployment, or performance claims.

### Impact and next action

`DEV-03` remains in progress. The input and review-map pages now have more accurate progressive-enhancement contracts, while real browser/accessibility evaluation remains required before treating the map journey as complete. `DEV-04` remains blocked by the approved dependency; CI/CD workflow YAML, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-10-01 — DEV-03 functional boundary closed; browser suite deferred to Phase 3

**Phase/task:** Phase 2 `DEV-03` completion decision; Phase 3/`DEV-10` browser-evidence planning\
**Specification trace:** `US-01`; `US-02`; `FR-01`; `FR-02`; `FR-19`; `QR-01`; `QR-03`; `QR-05`; `QR-11`\
**Thesis theme:** Scope control, test-layer sequencing, and critical reflection\
**Environment:** Documentation and test-strategy review of the approved technical plan and completed local evidence; no browser suite, live provider, CI/CD, deployment, Hetzner, or runtime environment action\
**Question or hypothesis:** Does requiring a standalone browser suite before fixture offers exist strengthen evidence, or does it create a low-value partial path contrary to the approved test-layer sequence?

### Decision

The Phase 2 `DEV-03` functional slice is complete. Its map/form/database/access behaviour has ordinary Web, real-PostGIS, static JavaScript/markup, and the earlier local input-map smoke evidence. The remaining full browser and assistive-technology journey is deliberately moved to its already approved Phase 3/`DEV-10` position, where it can cover one meaningful fixture flow: sign-in, selection, offers, simulated checkout, fulfilment, and result presentation.

### Rationale and limitation

Adding Playwright or a browser framework now would create test-host, browser-binary, fixture-identity, PostGIS, and Leaflet/OSM-network setup for an incomplete map-only path. That would not replace the planned end-to-end fixture browser proof and would add maintenance before the user journey exists. This decision does **not** claim that browser automation, keyboard navigation, screen-reader use, or full accessibility has passed. It preserves those as explicit Phase 3 evidence.

### Impact and next action

`DEV-04` is now ready: implement deterministic fixture offer discovery and the no-offer path using a semantic match from persisted selection values, not generated selection IDs. CI/CD workflow YAML, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-10-02 — Bounded fixture-offer catalogue component

**Phase/task:** Phase 2 `DEV-04` partial Domain slice\
**Specification trace:** `US-12` AC2–AC4; `FR-05`; `FR-22`; `QR-01`; `QR-03`; `QR-05`\
**Thesis theme:** Test-driven development, deterministic fixture design, and scope-controlled quality evidence\
**Environment:** Fresh disposable local clone; .NET SDK `10.0.402`; xUnit Domain tests; fixture files only; no PostGIS profile, browser, live provider, network client, CI/CD, deployment, Hetzner, or public endpoint\
**Question or hypothesis:** Can the fixture catalogue provide stable, bounded, presentation-safe offer metadata without confusing versioned fixture cases with generated persisted selection IDs?

### Method or change

The offer catalogue key was renamed from the ambiguous `SelectionId` to `FixtureCaseId`. Each offer now carries a small WGS84 bounding-box context suitable for a future catalogue listing, not a fulfilled-result preview. The provider validates required fields and finite in-range bounding boxes, sorts each fixture case by acquisition timestamp then ordinal offer ID, and applies the configured maximum before exposing an immutable/read-only snapshot.

Two focused tests were added after the initial provider returned a mutable array and accepted duplicate offer identifiers within one fixture case. Those tests were deliberately red: `2` failed and `3` passed. The provider now rejects duplicate IDs and uses a read-only collection, while returning an empty result for an unmapped case. Follow-on component tests cover a non-positive configured maximum and non-finite spatial coordinates. This is still a pure fixture component; it does not receive a browser value or a persisted selection GUID.

### Evidence

- Component and contract tests: [FixtureOfferProviderTests.cs](../../tests/DarkVessels.Domain.Tests/Offers/FixtureOfferProviderTests.cs)
- Pure offer-catalogue implementation: [FixtureOfferProvider.cs](../../src/DarkVessels.Domain/Offers/FixtureOfferProvider.cs)
- Versioned offer fixture: [offers.json](../../fixtures/v1/offers.json)
- Focused TDD red run: `2` failed, `3` passed (mutable returned set and duplicate offer IDs).
- Focused green run: `8` passed, `0` failed, `0` skipped.
- Full Domain regression: `55` passed, `0` failed, `0` skipped.
- Default offline solution regression: Domain `55` passed; Infrastructure `2` passed and `10` explicit PostGIS tests skipped; Web `42` passed and `7` explicit PostGIS tests skipped.
- AI assistance and local verification: AI assisted implementation and a read-only design review; the failing and passing test runs and documentation update were executed locally.

### Observed result

For the trusted fixture catalogue, repeated lookups of a fixture case return the same ordered offer IDs and safe spatial context. Per-case output is bounded, cannot be mutated through the returned list, and duplicate IDs are rejected at construction. Unknown or unmapped fixture cases return an empty set without contacting a provider.

### Interpretation and limitation

This is component-level evidence for deterministic fixture metadata only. It does **not** yet prove the essential semantic matcher from a persisted selection's fixture source mode, AOI, inclusive dates, and requested collection set; therefore it does not establish an actual `selection-no-offer` persisted path. It also does not prove ownership filtering, HTTP/Razor rendering, safe no-offer messaging, checkout prevention, database persistence, live Copernicus access, browser automation/accessibility, CI/CD, deployment, Hetzner operation, or performance.

### Impact and next action

`DEV-04` is in progress. Implement and test the Infrastructure semantic matcher/catalogue next, then call it only after the existing authorised selection read succeeds. The UI must label fixture catalogue metadata accurately and show an explicit no-offer state with no checkout control. CI/CD workflow YAML, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-10-03 — Embedded semantic fixture-offer matcher

**Phase/task:** Phase 2 `DEV-04` partial Infrastructure slice\
**Specification trace:** `US-12` AC2–AC4; `FR-05`; `FR-22`; `QR-01`; `QR-03`; `QR-05`; `QR-12`\
**Thesis theme:** Test-driven development, deterministic reconstruction, defensive fixture validation, and access-boundary design\
**Environment:** Fresh disposable local clone; .NET SDK `10.0.402`; xUnit offline Infrastructure component tests; embedded `fixtures/v1` resources; no PostGIS profile, browser, live provider, network client, CI/CD, deployment, Hetzner, or public endpoint\
**Question or hypothesis:** Can a platform reconstruct deterministic fixture-offer discovery from the persisted selection semantics while keeping generated IDs and ownership values out of fixture lookup?

### Method or change

The initial matcher test project was compile-red (`CS0234`) because the `DarkVessels.Infrastructure.Offers` boundary did not exist. The new singleton-capable catalogue embeds the v1 manifest, selections, and offers into the Infrastructure assembly instead of reading runtime filesystem paths. At load time it validates schema version, fixture source mode, configured maximum, allowed collections, valid GeoJSON selection cases, explicit offer-set coverage, selected-collection compatibility, offer timestamps, and spatial bounding-box shape before constructing the already-tested Domain provider.

Discovery accepts an already-authorised `PersistedDataSelection`, has no HTTP/database/provider operation, and fails closed unless its source mode is exactly `fixture`, AOI is valid non-empty SRID-4326 geometry, dates match exactly, requested collections form the same non-duplicate set, and the AOI is topologically equal to one trusted fixture polygon. The selection ID, owner, and organisation are intentionally absent from the predicate. The result distinguishes a semantically matched known no-offer fixture case from an unmatched selection without exposing the fixture-case ID.

### Evidence

- Offline matcher tests: [FixtureOfferCatalogTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Offers/FixtureOfferCatalogTests.cs)
- Embedded catalogue implementation: [FixtureOfferCatalog.cs](../../src/DarkVessels.Infrastructure/Offers/FixtureOfferCatalog.cs)
- Resource declaration: [DarkVessels.Infrastructure.csproj](../../src/DarkVessels.Infrastructure/DarkVessels.Infrastructure.csproj)
- Test fixture date helper: [SpatialFixtureLoader.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Selections/SpatialFixtureLoader.cs)
- Initial compile-red: `CS0234` because `DarkVessels.Infrastructure.Offers` was absent.
- Focused matcher green run: `8` passed, `0` failed, `0` skipped.
- Default offline solution regression: Domain `55` passed; Infrastructure `10` passed and `10` explicit PostGIS tests skipped; Web `42` passed and `7` explicit PostGIS tests skipped.
- AI assistance and local verification: AI assisted implementation and read-only design/security reviews; red/green and regression commands were executed locally.

### Observed result

A persisted selection with a fresh GUID, reversed polygon orientation, and reversed requested-collection order resolves the expected ordered fixture offers. A semantically matching `selection-no-offer` resolves as a known fixture case with zero offers. Non-fixture source mode, an altered date, a different or duplicate collection set, invalid SRID, and changed ownership/organisation values are explicitly tested so the matcher cannot use those values as a fixture lookup shortcut.

### Interpretation and limitation

This is offline component evidence for fixture catalogue loading and semantic selection matching. It does **not** yet prove that the persisted selection was obtained through the production ownership filter immediately before discovery, that a Razor page renders safe offer metadata or a clear no-offer state, that checkout is prevented, that no order/job is created, or that a real PostGIS-reloaded geometry matches. It also does not prove browser automation/accessibility, live Copernicus access, CI/CD, deployment, Hetzner operation, or performance. The matcher neither contacts nor validates a live provider.

### Impact and next action

`DEV-04` remains in progress. Register the fixture discovery boundary in the Web composition root, call it only after the existing visible-selection lookup succeeds, and add ordinary Web tests for authorised offer rendering, the known no-offer state, and zero discovery calls for unknown/unowned requests. CI/CD workflow YAML, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-10-04 — Authorised fixture offer review and no-offer presentation

**Phase/task:** Phase 2 `DEV-04` functional completion; `DEV-05` readiness decision\
**Specification trace:** `US-12` AC2–AC4; `US-11` AC4; `FR-02`; `FR-05`; `FR-22`; `QR-01`; `QR-03`; `QR-05`; `QR-12`\
**Thesis theme:** Test-driven Web composition, ownership-boundary sequencing, output encoding, and critical reflection\
**Environment:** Fresh disposable local clone; .NET SDK `10.0.402`; xUnit/WebApplicationFactory with fixture identity, recording read/discovery boundaries, and embedded fixture catalogue; no PostGIS profile, browser, live provider, network client, CI/CD, deployment, Hetzner, or public endpoint\
**Question or hypothesis:** Can the review route expose useful deterministic catalogue context only after the established visible-selection boundary, while making no-offer behaviour clear and keeping both implementation and output safely scoped?

### Method or change

New ordinary Web tests first expected the review handler to call discovery after the visible-selection read, render safe catalogue metadata, show a no-offer state with no checkout control, and never discover offers for a non-visible selection. The initial run was behaviour-red: `2` failed and `1` passed because the handler stopped after the read and did not call discovery.

The Web composition root now registers one embedded fixture catalogue as the discovery service. The details handler performs the existing trusted-user/visible-selection lookup first, returns `404` for a missing result, and calls discovery only after it has a visible persisted selection. The Razor page renders only collection, UTC acquisition time, source identifier, and formatted bounding-box context under an explicit fixture-catalogue label. It deliberately does not render a fixture case ID, offer ID, owner, organisation, quote, thumbnail, preview, or checkout control. A generic no-offer message covers both known no-offer and unmatched fixture outcomes without revealing which occurred. An additional regression test verifies Razor encodes markup-like source text as text.

### Evidence

- Offer-review acceptance tests: [SelectionOfferReviewTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionOfferReviewTests.cs)
- Recording test boundaries: [SelectionReviewWebFactory.cs](../../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionReviewWebFactory.cs)
- Handler ordering boundary: [Details.cshtml.cs](../../src/DarkVessels.Web/Pages/Selections/Details.cshtml.cs)
- Safe offer/no-offer markup: [Details.cshtml](../../src/DarkVessels.Web/Pages/Selections/Details.cshtml)
- Fixture discovery registration: [Program.cs](../../src/DarkVessels.Web/Program.cs)
- Initial focused red run: `2` failed and `1` passed because discovery was not invoked after a visible read.
- Focused green run: `4` passed, `0` failed, `0` skipped.
- Full Web regression: `46` passed, `0` failed, `7` explicit PostGIS tests skipped.
- Default offline solution regression: Domain `55` passed; Infrastructure `10` passed and `10` explicit PostGIS tests skipped; Web `46` passed and `7` explicit PostGIS tests skipped.
- AI assistance and local verification: AI assisted implementation and a read-only boundary review; the failing/passing runs and documentation update were executed locally.

### Observed result

The handler sequence is `read → discover` for a visible selection, and a hidden/non-visible selection ends at the safe `404` with zero discovery calls. The offer page labels fixture metadata, shows the required human-readable fields, HTML-encodes source text, and does not emit the internal fixture case, ownership values, or a checkout control. A zero-offer result renders an explicit generic message and no offer list.

### Interpretation and limitation

This is ordinary HTTP/WebApplicationFactory evidence with a recording discovery service, not a production PostGIS offer-route run or browser-executed result. Existing real PostGIS tests remain the evidence for the persisted ownership filter; this slice proves the handler respects its `null` result, not the filter's query implementation. It does **not** create an order/job, prove a future checkout request is rejected for no offers, display a quote, fulfil data, show a preview, make a Copernicus request, execute JavaScript/browser accessibility, run CI/CD, deploy, operate Hetzner, or measure performance.

### Impact and next action

The fixture offer-discovery/no-offer functional slice (`DEV-04`) is complete. The completed access foundation `DEV-02A` is sufficient to begin `DEV-05` while broader role coverage in `DEV-02` remains ongoing. Next, define test-first simulated checkout/order/investigation boundaries, including explicit zero-order/zero-job assertions for no-offer and abandoned paths. CI/CD workflow YAML, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-10-05 — Trusted checkout aggregate and fixture quote snapshot

**Phase/task:** Phase 2 `DEV-05` foundation\
**Specification trace:** `US-11` AC2–AC3; `US-05` AC1; `FR-03`; `FR-04`; `FR-09`; `FR-20`; `QR-01`; `QR-02`; `QR-12`\
**Thesis theme:** Test-driven development, trusted-data boundaries, reproducible fixtures, and precise limitation tracking\
**Environment:** Fresh disposable local clone; .NET SDK `10.0.402`; xUnit offline Domain and Infrastructure-component tests; embedded `fixtures/v1` resources; no active PostGIS profile, browser, live provider, network client, CI/CD, deployment, Hetzner, or public endpoint\
**Question or hypothesis:** Can the checkout model create one queued investigation from only a server-issued confirmation and a server-trusted fixture offer snapshot, without accepting price, requester, fixture case, or outcome from a browser?

### Method or change

The first aggregate test was compile-red (`CS0246`) because `SelectedOfferSnapshot` did not yet exist. The earlier sequential in-memory checkout experiment was replaced rather than wired into production: its raw string identity fields, unmapped order, and lookup-then-add seam could not establish a durable checkout guarantee.

The Domain model now has a typed `CheckoutConfirmation` containing only a non-empty server-issued confirmation GUID, a selection GUID, and an offer ID. `PurchaseOrder.Create` receives requester-derived owner/organisation and a trusted immutable `SelectedOfferSnapshot`; it creates exactly one linked queued `Investigation` with a generated investigation ID, source mode, and opaque fixture outcome ID. `SimulatedQuote` accepts only an uppercase three-letter currency, positive amount, and explicit simulated/no-payment label. The aggregate contains no payment provider, cart, browser DTO, fixture-case ID, or live-provider behaviour.

A second test was compile-red (`CS1061`) because fixture offers did not expose quote or outcome values. The embedded fixture catalogue now reads and validates `simulatedQuote` and `outcomeId` from trusted local JSON, then exposes them as part of each bounded read-only `FixtureOffer`. The actual JSON remains the source of the values; tests do not hard-code a browser-originated price or outcome.

### Evidence

- Aggregate tests: [PurchaseOrderTests.cs](../../tests/DarkVessels.Domain.Tests/Checkout/PurchaseOrderTests.cs)
- Checkout Domain model: [CheckoutConfirmation.cs](../../src/DarkVessels.Domain/Checkout/CheckoutConfirmation.cs)
- Investigation order link: [Investigation.cs](../../src/DarkVessels.Domain/Investigations/Investigation.cs)
- Fixture-offer contract tests: [FixtureOfferProviderTests.cs](../../tests/DarkVessels.Domain.Tests/Offers/FixtureOfferProviderTests.cs) and [FixtureOfferCatalogTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Offers/FixtureOfferCatalogTests.cs)
- Embedded catalogue: [FixtureOfferCatalog.cs](../../src/DarkVessels.Infrastructure/Offers/FixtureOfferCatalog.cs)
- Initial red runs: `CS0246` for the absent selected-offer snapshot; `CS1061` for absent fixture quote/outcome properties.
- Focused green runs: Domain checkout/offer tests `11` passed, `0` failed, `0` skipped; Infrastructure fixture-catalogue tests `9` passed, `0` failed, `0` skipped.
- Default offline solution regression: Domain `57` passed; Infrastructure `11` passed and `10` explicit PostGIS tests skipped; Web `46` passed and `7` explicit PostGIS tests skipped.
- AI assistance and local verification: AI assisted implementation and read-only design reviews; the red/green and regression commands were executed locally.

### Observed result

A valid trusted confirmation and offer snapshot produces one order object with one linked queued investigation, preserving the single selected offer, simulated DKK quote, source mode, and fixture outcome ID. Invalid empty confirmation/selection IDs and a quote that is not explicitly simulated/no-payment are rejected before an order can be constructed. A fixture selection resolves quote and outcome values only from embedded JSON.

### Interpretation and limitation

This is Domain and offline fixture-catalogue evidence, not durable checkout evidence. There is no `PurchaseOrder` table, transaction, unique confirmation constraint, revalidation service, protected Web checkout envelope, Razor confirmation form, order page, or proof that repeated/concurrent confirmation returns one persisted order/job. No-order/no-job assertions for unavailable offers and abandoned checkout are still absent. The fixture outcome is intentionally carried as its opaque ID (for example `outcome-no-data`); the current worker has not been changed to process it, which remains `DEV-06` work. No payment, Copernicus, image acquisition, browser execution/accessibility, CI/CD, deployment, Hetzner, or performance behaviour was exercised.

### Impact and next action

`DEV-05` is now in progress. Next, create real PostGIS persistence mapping and a server-revalidated checkout confirmation service: it must obtain the visible selection from trusted requester context, rediscover the exact offer, snapshot it, write one order and one linked queued investigation atomically, and prove the repeat/no-offer/unowned paths. CI/CD workflow YAML, deployment configuration, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-10-06 — Durable fixture checkout confirmation proven in local PostGIS

**Phase/task:** Phase 2 `DEV-05` Infrastructure persistence/confirmation slice\
**Specification trace:** `US-00` AC2–AC3; `US-05` AC1; `US-11` AC2–AC4; `US-12` AC3; `FR-02`; `FR-03`; `FR-04`; `FR-09`; `FR-18`; `FR-20`; `FR-22`; `QR-01`; `QR-02`; `QR-12`; `QR-14`\
**Thesis theme:** TDD, durable idempotency boundaries, tenant isolation, real spatial persistence, and evidence limitation discipline\
**Environment:** Fresh disposable local PostGIS profile bound to loopback only; .NET SDK `10.0.402`; xUnit, EF Core/Npgsql/PostGIS, embedded fixture catalogue; container stopped and removed after verification; no live provider, payment provider, browser, CI/CD, deployment, Hetzner, or public endpoint\
**Question or hypothesis:** Can a fixture checkout confirmation re-authorise the persisted selection and rediscover the exact selected offer before atomically creating one durable order and one linked queued investigation, while failing closed without writes for unavailable or invisible inputs?

### Method or change

New model/service tests were compile-red (`CS0234`) because the Infrastructure checkout boundary did not exist. The persistence model now maps `PurchaseOrder` to `purchase_orders`, a unique checkout-confirmation key, a required selection foreign key, a required one-to-one investigation foreign key with its own unique key, and required owned selected-offer/spatial-context/simulated-quote columns. The former selection-only access predicate was extracted into `DataSelectionVisibility`, so the existing read service and checkout service use the same Buyer-own/Analyst-organisation rules.

`CheckoutConfirmationService` accepts only a trusted `RequestingUser`, a typed confirmation ID/selection ID/offer ID, and an ID generator. It first returns a matching caller-owned replay when one exists; otherwise it retrieves the visible selection, invokes only the embedded fixture offer catalogue, requires an exact offer ID, snapshots the returned metadata and quote, then writes the order graph inside an explicit transaction. It derives new order owner/organisation only from the trusted requester. The safe result intentionally does not distinguish no offer, invalid offer, invisible selection, or an incompatible replay. The unique-constraint branch reloads a matching order through a new context for a future concurrent collision, but no concurrent execution was claimed in this run.

Because the new required relation changes the disposable schema, the checkout integration tests deliberately recreate only `darkvessels_test`; no migration was added. Existing PostGIS cleanup now removes investigations, orders, then selections. The older fixture-worker persistence test now seeds a valid order graph rather than a detached investigation, preserving its legacy `fixture`/`no_data` processor proof without incorrectly claiming that the new opaque fixture outcome IDs are fulfilled.

### Evidence

- EF model test: [PurchaseOrderModelTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Persistence/PurchaseOrderModelTests.cs)
- Local PostGIS checkout scenarios: [CheckoutConfirmationServiceTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Checkout/CheckoutConfirmationServiceTests.cs)
- Confirmation boundary: [CheckoutConfirmationService.cs](../../src/DarkVessels.Infrastructure/Checkout/CheckoutConfirmationService.cs)
- Persistence mapping: [DataSelectionDbContext.cs](../../src/DarkVessels.Infrastructure/Persistence/DataSelectionDbContext.cs)
- Shared trusted selection predicate: [DataSelectionReadService.cs](../../src/DarkVessels.Infrastructure/Access/DataSelectionReadService.cs)
- Required-order worker fixture: [FixtureInvestigationProcessorTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Workers/FixtureInvestigationProcessorTests.cs)
- Initial focused red run: `CS0234` because `DarkVessels.Infrastructure.Checkout` was absent.
- Offline mapping run: `1` passed and `4` explicit PostGIS checkout tests skipped until the intentional profile was started.
- Focused local checkout/PostGIS run: `4` passed, `0` failed, `0` skipped.
- Full local Infrastructure/PostGIS run: `14` passed, `0` failed, `0` skipped; full local Web/PostGIS regression: `7` passed, `0` failed, `0` skipped.
- Final default offline solution regression: Domain `57` passed; Infrastructure `12` passed and `14` explicit PostGIS tests skipped; Web `46` passed and `7` explicit PostGIS tests skipped.
- The loopback-only test container was stopped and removed after the run.
- AI assistance and local verification: AI assisted implementation and read-only design reviews; the red/green, PostGIS, regression, and teardown commands were executed locally.

### Observed result

For the canonical `selection-valid-both` AOI and offered Sentinel-1 product, Buyer A receives one order with one `Queued` investigation, correct trusted owner/organisation, source mode, DKK simulated quote, opaque outcome ID, and stable order ID on sequential replay. A known no-offer fixture, an unknown offer ID, and Buyer B attempting Buyer A's selection each return the same generic unavailable result and leave both persistent counts at zero. A same-organisation analyst can confirm a visible buyer selection; the created order belongs to that analyst, not to the selection owner. All 14 Infrastructure and 7 Web tests passed against the fresh local profile after adapting the required foreign-key cleanup order.

### Interpretation and limitation

This is a local service/persistence proof, not an end-to-end checkout experience. It does not yet generate or protect the checkout confirmation in a Web GET, render a simulated quote, use antiforgery confirmation POST, prove user cancellation/abandonment, render an order/status page, or implement order access routes. Replay was tested sequentially; the database unique index and unique-conflict reload branch are present, but simultaneous callers were not orchestrated. The processor still recognises only its legacy `no_data` test outcome, not the opaque `outcome-no-data` from a real new checkout. The test schema is recreated with `EnsureDeletedAsync`/`EnsureCreatedAsync` on a safeguarded disposable local database, so this is not migration, CI/CD, server, load, performance, live Copernicus, payment, or deployment evidence.

### Impact and next action

`DEV-05` remains in progress. Next, add the protected server-rendered simulated checkout page: an authorised GET must rediscover a chosen offer, display the selection/offer/quote with a clear no-payment statement, issue a protected confirmation envelope without writing an order, and POST it through the durable service. The Web tests must prove no-offer/unavailable and abandoned GET paths create no order/job; infrastructure/deployment/Hetzner work remains deferred to an owner-present session.

## LOG-2026-11-10-07 — Protected simulated checkout and order status proven

**Phase/task:** Phase 2 `DEV-05` Web checkout/order-read slice\
**Specification trace:** `US-00` AC2–AC3; `US-05` AC1; `US-11` AC2–AC4; `US-12` AC3; `FR-02`; `FR-03`; `FR-04`; `FR-09`; `FR-18`; `FR-20`; `FR-22`; `QR-01`; `QR-02`; `QR-03`; `QR-12`; `QR-14`\
**Thesis theme:** TDD, server-trusted checkout data, antiforgery and resource isolation, durable integration evidence, and explicit limitation tracking\
**Environment:** Fresh disposable local clone; .NET SDK `10.0.402`; xUnit/WebApplicationFactory with fixture Identity, EF Core/Npgsql/PostGIS, and embedded fixtures; one loopback-only disposable PostGIS profile run sequentially and removed after verification; no real browser, payment provider, live provider, CI/CD, deployment, Hetzner, public endpoint, or production configuration\
**Question or hypothesis:** Can an authorised fixture user safely review and confirm a server-selected simulated offer without trusting browser-supplied order data, while an actual HTTP-to-PostGIS path creates exactly one queued order for sequential replay and exposes it only to the permitted role/organisation?

### Method or change

The first Web tests were written before the checkout namespace and test host existed, producing a compile-red state (`CS0234` for the missing `DarkVessels.Web.Checkout` namespace and `CS0246` for the missing `CheckoutWebFactory`). The page flow was then implemented around two narrow server boundaries rather than a browser DTO: a checkout GET first derives `RequestingUser` from the authenticated session, re-reads the visible selection, rediscovers the requested fixture offer, and creates a new typed confirmation. `CheckoutConfirmationEnvelopeProtector` serialises that confirmation with the trusted user ID, organisation ID, and role and protects it with ASP.NET Core data protection. The protected value is the only checkout-specific hidden form value.

The antiforgery-protected POST unprotects the envelope for the current requester and requires its selection ID to equal the route before invoking the existing durable confirmation service. That service still independently reauthorises the selection and rediscovers the exact offer before writing. A tampered envelope, a confirmation posted by a different authenticated user, or an envelope posted on a different selection route fails closed without calling the durable boundary. A GET never calls the confirmation service, so merely reviewing or leaving the form does not issue an order command.

The Razor checkout page displays only human-readable selection bounds/date range and server-returned fixture offer, quote, and explicit no-payment context. The order route calls a new `PurchaseOrderReadService`, which allows Buyer-own and same-organisation Maritime Analyst reads while returning no customer order to another buyer, another organisation, or a Platform Operator. Its safe queued-status page contains fixture/quote/status fields but no owner, organisation, or checkout-confirmation identifier.

The real PostGIS Web tests seed exact semantic fixture selections, not a browser-created offer or quote. They exercise cookie sign-in → checkout GET → protected form POST → actual `CheckoutConfirmationService` transaction → protected order page. The valid test reuses the same confirmation form to exercise sequential replay. Separate real HTTP cases prove a no-offer fixture and an invisible selection both return a safe `404` with no persisted order or investigation. The disposable container was stopped and removed after the sequential runs.

### Evidence

- Envelope implementation and focused tests: [CheckoutConfirmationEnvelopeProtector.cs](../../src/DarkVessels.Web/Checkout/CheckoutConfirmationEnvelopeProtector.cs) and [CheckoutConfirmationEnvelopeProtectorTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Checkout/CheckoutConfirmationEnvelopeProtectorTests.cs)
- Checkout handler/page and recording-boundary tests: [Checkout.cshtml.cs](../../src/DarkVessels.Web/Pages/Selections/Checkout.cshtml.cs), [Checkout.cshtml](../../src/DarkVessels.Web/Pages/Selections/Checkout.cshtml), [CheckoutWebFactory.cs](../../tests/DarkVessels.Web.IntegrationTests/Checkout/CheckoutWebFactory.cs), and [SelectionCheckoutTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Checkout/SelectionCheckoutTests.cs)
- Protected order access/page and actual visibility query: [PurchaseOrderReadService.cs](../../src/DarkVessels.Infrastructure/Orders/PurchaseOrderReadService.cs), [Details.cshtml.cs](../../src/DarkVessels.Web/Pages/Orders/Details.cshtml.cs), [Details.cshtml](../../src/DarkVessels.Web/Pages/Orders/Details.cshtml), [OrderDetailsTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Checkout/OrderDetailsTests.cs), and [PurchaseOrderReadServiceTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Orders/PurchaseOrderReadServiceTests.cs)
- Actual Web/PostGIS checkout fixture and scenarios: [PostGisCheckoutWebFactory.cs](../../tests/DarkVessels.Web.IntegrationTests/Checkout/PostGisCheckoutWebFactory.cs) and [CheckoutPostGisTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Checkout/CheckoutPostGisTests.cs)
- Initial test-first compile-red: missing checkout envelope namespace/test factory (`CS0234`/`CS0246`) before the Web flow was implemented. The later PostGIS test fixture initially exposed a sealed-base-class/missing-fixture-import compile issue (`CS0509`/`CS0246`), corrected only by opening the reusable test fixture and importing the existing guarded attribute.
- Focused ordinary checkout/order suite: `11` passed, `0` failed, `3` explicit PostGIS tests skipped.
- Focused real PostGIS proofs: purchase-order visibility `4` passed, `0` failed, `0` skipped; Web checkout `3` passed, `0` failed, `0` skipped.
- Full sequential local PostGIS regressions: Infrastructure `18` passed, `0` failed, `0` skipped; Web `10` passed, `0` failed, `0` skipped.
- Final default offline solution regression: Domain `57` passed; Infrastructure `12` passed and `18` explicit PostGIS tests skipped; Web `56` passed and `10` explicit PostGIS tests skipped.
- AI assistance and local verification: AI assisted the test-first implementation and two independent read-only reviews. The red states, focused/default tests, local PostGIS runs, teardown, and documentation audit were executed locally.

### Observed result

For a signed-in Buyer A with the semantic Sentinel-1 fixture selection, the HTTP GET rendered a simulated DKK quote, bounded AOI context, and no-payment statement, while the ordinary recording test observed `read → discover → protect` with no confirmation call. The POST redirected to a protected order route, where the actual database contained exactly one Buyer A/order-organisation snapshot and one `Queued` investigation; posting the same protected form again redirected to the same order and did not add another record. The order route rendered `Queued`, the fixture source identifier, and the simulated quote, without owner or organisation data.

No-offer and invisible-selection GETs returned a safe `404` and left both persistent collections empty. The actual order-read integration tests returned Buyer A's order to Buyer A, returned an Alpha order to the Alpha analyst, and denied a different Alpha buyer, a Beta buyer, and the Platform Operator. The ordinary Web tests also showed that changing the protected value, changing the signed-in requester, or changing the selection route prevented any confirmation-service call.

### Interpretation and limitation

This is a local `WebApplicationFactory`/PostGIS integration result, not a real-browser, JavaScript, accessibility, external-authentication, payment, or deployment result. The GET no-call assertion establishes an order-command boundary for an abandoned form; it does not observe a human cancelling a browser navigation. Sequential replay is proven through the same HTTP confirmation, but simultaneous callers have not exercised the unique-constraint recovery branch. The confirmation envelope currently has no explicit expiry and server/deployment data-protection-key persistence is not configured; the durable service's reauthorisation/re-discovery remains the authoritative defence and expiry/key management is deferred hardening.

The queued order is not yet fulfilled: the worker has not been updated for the newer opaque fixture outcome IDs, and no result/provenance page or simulated marker map exists. This does not prove migrations, CI/CD, performance, live Copernicus, real imagery, vessel detection, a hosted worker, Hetzner operation, or production data-protection/Identity configuration. The test schema is still recreated in the safeguarded disposable test database only.

### Impact and next action

`DEV-05` remains in progress solely for an orchestrated concurrent duplicate-confirmation/collision-recovery proof and any intentionally scoped checkout hardening. The ordinary and local HTTP/PostGIS checkout/order-read paths are now evidenced. `DEV-06` remains the next functional slice for fixture fulfilment, lifecycle/provenance persistence, and safe result review; the full browser and accessibility journey remains deliberately deferred to `DEV-10`. CI/CD workflow YAML, deployment configuration, secret provisioning, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-10-08 — Concurrent checkout recovery and no-side-effect GET proven

**Phase/task:** Phase 2 `DEV-05` functional completion\
**Specification trace:** `US-05` AC1; `US-11` AC3 and AC5; `FR-03`; `FR-04`; `FR-09`; `FR-20`; `QR-01`; `QR-02`; `QR-03`; `QR-12`\
**Thesis theme:** Controlled concurrency testing, durable exactly-once boundaries, integration-quality evidence, and limitation-aware TDD\
**Environment:** Fresh disposable local clone; .NET SDK `10.0.402`; xUnit, EF Core/Npgsql/PostGIS, and embedded fixture catalogue; loopback-only disposable PostGIS profile; Infrastructure and Web categories run sequentially; test container/network removed after verification; no browser, payment provider, live provider, CI/CD, deployment, Hetzner, public endpoint, or production configuration\
**Question or hypothesis:** When two valid callers miss the same checkout replay lookup before either writes, can the unique confirmation key and recovery read still return one logical queued order to both callers; and does a valid checkout GET leave the durable database unchanged before confirmation?

### Method or change

The recovery branch in `CheckoutConfirmationService` already existed after the durable sequential slice, but had no concurrent execution evidence. A new PostGIS-only test wraps the immutable embedded fixture catalogue in a test-local two-party `Barrier`. Each `ConfirmAsync` call completes its initial replay lookup before it can enter `Discover`; the barrier releases them only when both are at that point. The test uses two service instances and a thread-safe queue of fixed IDs, starts both confirmations concurrently, and applies explicit barrier/task time limits so a scheduling problem fails rather than hangs the suite.

After the barrier, both calls can create an order graph for the same confirmation. PostgreSQL permits only one `ux_purchase_orders_checkout_confirmation_id` row. The test asserts that both calls report confirmed with the same order ID and that one order/one queued investigation is stored. Given the controlled barrier proves both earlier replay queries missed and both calls generated order/investigation IDs, the successful second result is evidence that the existing `DbUpdateException` unique-violation reload branch recovered rather than a preflight replay lookup avoiding the collision.

A separate real Web/PostGIS test was added for the valid checkout GET without POST. It checks the rendered simulated checkout/cancel/envelope contract and queries the actual order collection before any confirmation; both order and investigation counts remain zero. This strengthens the earlier recording-double GET/no-call evidence with a durable no-side-effect proof, while still not claiming a human browser-cancellation observation.

### Evidence

- Controlled concurrency test and bounded fixture barrier: [CheckoutConfirmationServiceTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Checkout/CheckoutConfirmationServiceTests.cs)
- Recovered service boundary and unique constraint name: [CheckoutConfirmationService.cs](../../src/DarkVessels.Infrastructure/Checkout/CheckoutConfirmationService.cs) and [DataSelectionDbContext.cs](../../src/DarkVessels.Infrastructure/Persistence/DataSelectionDbContext.cs)
- Real valid-GET no-side-effect test: [CheckoutPostGisTests.cs](../../tests/DarkVessels.Web.IntegrationTests/Checkout/CheckoutPostGisTests.cs)
- New concurrency test offline compile: `0` passed, `0` failed, `1` explicit PostGIS test skipped until the deliberate profile was started.
- Focused concurrent PostGIS run: `1` passed, `0` failed, `0` skipped.
- Full local Infrastructure/PostGIS regression after the concurrency test: `19` passed, `0` failed, `0` skipped.
- Focused valid-checkout-GET/PostGIS run: `1` passed, `0` failed, `0` skipped; full local Web/PostGIS regression: `11` passed, `0` failed, `0` skipped.
- Final default offline solution regression: Domain `57` passed; Infrastructure `12` passed and `19` explicit PostGIS tests skipped; Web `56` passed and `11` explicit PostGIS tests skipped.
- The loopback-only test container and network were stopped/removed after each verification run.
- AI assistance and independent review: AI assisted the test-first coverage expansion and an independent read-only test-design review confirmed the barrier precondition and recovery inference; the local test/teardown commands were executed locally.

### Observed result

Both concurrent Buyer A confirmations reached fixture discovery, then returned the same confirmed order ID. The database contained exactly one order linked to exactly one `Queued` investigation. The test generated four unique IDs across the two concurrent attempts, establishing that the loser reached creation rather than returning from the initial replay read. A separately opened valid checkout page displayed the simulated checkout/cancel controls and protected envelope while the durable order collection remained empty.

### Interpretation and limitation

This is controlled local database concurrency evidence, not a load, browser, distributed-system, or production-throughput result. The collision is deliberately orchestrated inside one application process and one disposable PostgreSQL database; it does not prove resilience across process crashes, network partitions, multiple deployed application nodes, worker claim concurrency, or all database isolation modes. The recovery conclusion is an inference from the enforced two-miss barrier, unique database constraint, and identical successful results; the test does not expose an internal exception counter.

The valid GET proof establishes that server-side review alone does not persist work. It does not execute a human cancel gesture or browser navigation. Confirmation envelopes still have no explicit expiry and production data-protection key persistence remains deferred. Fulfilment of the queued outcome, terminal results/provenance, imagery/markers, live Copernicus, payment, CI/CD, deployment, performance, and Hetzner work remain outside this result.

### Impact and next action

`DEV-05` is complete as a functional fixture checkout/order-initiation slice. `DEV-06` is now ready: implement deterministic fixture fulfilment for the new opaque outcome IDs, persist lifecycle/provenance/result information, and extend the protected owner-visible order page to terminal outcomes. Browser/accessibility evidence remains deliberately in `DEV-10`; CI/CD, deployment configuration, secrets provisioning, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-10-09 — Opaque fixture no-data fulfilment proven

**Phase/task:** Phase 2 `DEV-06A` typed fixture-outcome/no-data slice\
**Specification trace:** `US-03` AC1; `US-05` AC2; `FR-04`; `FR-05`; `QR-01`; `QR-02`; `QR-03`; `QR-07`\
**Thesis theme:** TDD, explicit fixture contracts, server-trusted outcome handling, integration-quality evidence, and limitation-aware delivery\
**Environment:** Fresh disposable local clone; .NET SDK `10.0.402`; xUnit, EF Core/Npgsql/PostGIS, and versioned embedded fixtures; ordinary offline regression plus one loopback-only disposable PostGIS profile run; test container/network removed after verification; no browser, live provider, satellite imagery, payment provider, CI/CD, deployment, Hetzner, public endpoint, or production configuration\
**Question or hypothesis:** Can the opaque `outcome-no-data` identifier carried by a checkout-compatible fixture order be resolved only from the embedded v1 contract and reach a safe persisted terminal state without provider credentials or a network call?

### Method or change

The first outcome-catalogue tests were intentionally compile-red (`CS0234`) because the `DarkVessels.Infrastructure.Outcomes` boundary did not exist. The implementation now embeds the versioned fixture manifest and `outcomes.json`, validates their source-policy/version relationship and typed descriptors, and exposes only server-trusted outcome values. Success descriptors validate their fixture-only preview/provenance contract, but do not export provider provenance for persistence: a later success slice must derive authoritative provenance from the immutable selected-offer snapshot instead.

`FixtureInvestigationProcessor` now receives that catalogue and resolves the investigation's opaque outcome ID after entering its existing acquisition transition. This narrow slice executes only a typed `NoData` descriptor: it persists the fixture safe message code and terminal timestamp, and a second sequential processor call finds no queued record. The real PostGIS test uses the checkout-shaped `outcome-no-data` ID rather than the former legacy test literal.

### Evidence

- Typed embedded outcome boundary: [FixtureOutcomeCatalog.cs](../../src/DarkVessels.Infrastructure/Outcomes/FixtureOutcomeCatalog.cs) and [FixtureOutcomeCatalogTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Outcomes/FixtureOutcomeCatalogTests.cs)
- Processor boundary and opaque-ID PostGIS scenario: [FixtureInvestigationProcessor.cs](../../src/DarkVessels.Infrastructure/Workers/FixtureInvestigationProcessor.cs) and [FixtureInvestigationProcessorTests.cs](../../tests/DarkVessels.Infrastructure.IntegrationTests/Workers/FixtureInvestigationProcessorTests.cs)
- Initial test-first red state: `CS0234` for the absent outcome-catalogue namespace.
- Focused offline outcome run: `4` passed, `0` failed, `1` explicit PostGIS test skipped until the deliberate profile was started.
- Focused opaque no-data local PostGIS run: `1` passed, `0` failed, `0` skipped.
- Full local regressions: Infrastructure/PostGIS `35` passed, `0` failed, `0` skipped; Web/PostGIS `67` passed, `0` failed, `0` skipped.
- Final default offline solution regression: Domain `57` passed; Infrastructure `16` passed and `19` explicit PostGIS tests skipped; Web `56` passed and `11` explicit PostGIS tests skipped.
- The loopback-only test container and network were stopped and removed after the runs.
- AI assistance and independent review: AI assisted the test-first implementation; an independent read-only review checked the opaque-ID boundary and highlighted the selected-offer provenance requirement for the later success branch. Red/green, regression, PostGIS, teardown, and documentation-audit commands were run locally.

### Observed result

The processor resolved `outcome-no-data` from the embedded v1 fixture contract, persisted `NoData` with `no_matching_renderable_result`, and stored the acquisition/terminal timestamps. A repeated sequential invocation returned `false` and did not change the terminal investigation. The full local regressions remained green, and the disposable database profile was removed afterwards.

### Interpretation and limitation

This proves one deterministic local no-data terminal branch, not full fulfilment. The processor is not registered as a hosted worker and has no atomic/concurrent work claim. It does not yet execute successful processing, persist a result, use selected-offer provenance, normalise failed outcomes, display a protected result, render simulated markers, or provide retries. Unknown, successful, and failed descriptors remain deliberately unsupported by the executable processor and stay queued because the exception is raised before a save. This is not evidence of live Copernicus access, actual satellite downloads, imagery analysis, vessel detection, browser execution, CI/CD, deployment, performance, or Hetzner operation.

### Impact and next action

`DEV-06` is in progress. The next test-first slice will add the success lifecycle/result model and prove that persisted source mode, source identifier, and acquisition time come from the selected-offer snapshot—not generic outcome JSON—before a later protected result-review route. CI/CD workflow YAML, deployment configuration, secrets provisioning, and Hetzner work remain deferred to an owner-present session.

## LOG-2026-11-11-06 — GitFlow reconciliation preserves divergent local work

**Phase/task:** Repository-recovery and integration-branch setup; no product-scope change\
**Environment:** Local Git workspace and configured GitHub `origin`; no force push, deployment, CI/CD, workflow YAML, Hetzner, or production-environment action\
**Question or hypothesis:** Can a divergent local `main` be recovered without overwriting newer remote work, while preserving every local commit for audit and moving future integration to `develop`?

### Method or change

The repository began with local `main` six commits ahead and twenty commits behind `origin/main`. After fetching and comparing both histories, the divergent local branch was renamed to `recovery/local-main-before-reconciliation`; it retains all six original local-only commits unchanged. A new local `main` was created directly at `origin/main`, then `develop` was created from that verified remote baseline and published as its own upstream branch.

`feature/reconcile-local-work` was created from the recovery branch and rebased onto `develop`. Each replay conflict was inspected against the newer remote implementation before resolution. No local code was silently discarded: every local commit was explicitly skipped only after confirming that the remote sequence implemented the same behaviour or a broader successor. This log records that mapping; the immutable recovery branch remains the source for the original patches and evidence.

| Preserved local commit | Reconciliation result | Remote replacement/successor |
| --- | --- | --- |
| `b3f55f5` — requested collection sets | Superseded: remote retains canonical allowed/requested collection handling and its test coverage. | `974ac37` plus the validated-selection series. |
| `0b3f1da` — collection evidence | Superseded: remote task, traceability, and logbook evidence is broader and matches the retained implementation. | `LOG-2026-11-09-01` and current task/evidence records. |
| `520e78d` — validated selection persistence | Superseded: remote adds structural validation, trusted source-policy snapshotting, durable creation, and fresh-PostGIS no-write coverage. | `0d7e6ad`, `f815d2c`, `260d38a`, `d5caf2c`. |
| `384b336` — selection evidence | Superseded: remote records the broader map/create/review evidence for the retained path. | `LOG-2026-11-09-01` and related remote map commits. |
| `8e812a0` — fixture offer review | Superseded: remote has bounded catalogue loading, semantic persisted-selection matching, and authorised review. | `34d3095`, `13fe721`, `681cea9`. |
| `98422f0` — simulated checkout and order initiation | Superseded: remote has typed offer snapshots, requester-bound confirmation protection, durable order persistence, protected route tests, controlled two-caller recovery, and opaque outcome handling. | `ff82cc6`, `96cfd6f`, `f8115df`, `53b7566`, `2c1a435`. |

### Verification

- Full solution build: `0` warnings, `0` errors.
- Default offline suites: Domain `57` passed; Infrastructure `16` passed and `19` explicit PostGIS tests skipped; Web `56` passed and `11` explicit PostGIS tests skipped; all had `0` failures.
- Explicit disposable PostGIS suites, run sequentially: Infrastructure `19` passed and Web `11` passed; both had `0` failures/skips.
- The local PostGIS container and network were removed after the explicit checks.

### Interpretation and limitation

This reconciliation preserves the original six local commits without claiming that their alternative implementation was merged into the remote design. The feature branch contains only this audit record because no unique production or test change remained after the comparison. The remote checkout implementation is intentionally retained over the local alternative. This is Git-history and local verification work, not a new product acceptance result; the existing task and test evidence continues to describe the actual retained implementation.

### Impact and next action

Future work branches from `develop`, not `main`. After the reconciliation audit passes the normal regression set, it may be merged into `develop`; a later release PR, not this recovery, will move `develop` to `main`.

## LOG-2026-11-11-07 — Owner-approved early CI verification gate configured

**Phase/task:** Owner-approved early quality infrastructure — `CI-01` in progress; Phase 2 remains in progress\
**Specification trace:** `QR-01` to `QR-05`, `QR-07`, `QR-12`, `QR-14`, and new `QR-16`\
**Thesis theme:** TDD feedback, CI quality gates, reproducible test infrastructure, and evidence discipline\
**Environment:** Local GitFlow feature branch `feature/ci-quality-gates`; .NET SDK `10.0.402`; GitHub Actions workflow definitions; loopback-only disposable `postgis/postgis:17-3.6` profile; no hosted workflow execution, live Copernicus credential, SonarQube token, deployment, image publication, Hetzner action, or public endpoint

### Question or hypothesis

Can the implemented test-first layers be guarded before the fixture MVP is complete, without making CI depend on live data, hiding incomplete browser/deployment work, or embedding a secret in source control?

### Method or change

In an owner-present session, the project owner explicitly approved moving a lean verification gate earlier than the original Phase 3 timing. The new [`ci.yml`](../../.github/workflows/ci.yml) runs for every branch push and for pull requests targeting `develop` or `main`: it restores the SDK pinned by `global.json`, verifies formatting, builds Release with warnings as errors, runs every current default suite with TRX/OpenCover output, starts the existing disposable PostGIS profile, then executes the tagged Infrastructure and Web categories sequentially before teardown. Test artifacts are retained for 14 days.

The implementation does not add a deployment service, a production connection, live-provider access, an image registry, or a server action. The committed PostGIS password is the pre-existing disposable loopback test-profile value only. Browser tests are not invented or represented as passed because the intended end-to-end fixture browser suite has not yet been implemented.

The separately configured [`sonarqube-cloud.yml`](../../.github/workflows/sonarqube-cloud.yml) uses SonarScanner for .NET and waits for its quality gate only after the repository has the exact `SONAR_PROJECT_KEY` and `SONAR_ORGANIZATION` variables and `SONAR_TOKEN` secret. Until those owner-supplied values exist, the Sonar job is skipped rather than made to pass or fail under fabricated configuration.

The plan, product quality requirements, task backlog, test strategy, PostGIS runbook, evidence index, and README were updated to record the approved early exception. `QR-16` makes the test contract explicit: only implemented, credential-free test layers are gated now; browser, live, deployment, and performance gates join later with their own artefacts and controls.

### Verification

- Workflow YAML parses successfully and `git diff --check` reports no whitespace errors.
- `dotnet restore DarkVessels.sln` completed with SDK `10.0.402`.
- `dotnet format DarkVessels.sln --verify-no-changes --no-restore` completed without changes.
- Release build with `--warnaserror`: `0` warnings, `0` errors.
- Default fixture suites: Domain `57` passed; Infrastructure `16` passed and `19` explicit PostGIS tests skipped; Web `56` passed and `11` explicit PostGIS tests skipped; all had `0` failures.
- Explicit disposable PostGIS suites, executed sequentially with `DARKVESSELS_POSTGIS_CONNECTION` set to the documented loopback profile: Infrastructure `19` passed; Web `11` passed; both had `0` failures/skips.
- The temporary PostGIS container and network were removed after verification. An initial deliberately unconfigured tagged-test invocation skipped all `19` Infrastructure tests, confirming that the opt-in guard remains effective; the configured command then supplied the connection explicitly, exactly as the workflow does.

### Observed result

The repository now contains a locally preflighted CI definition that exercises every implemented automated test layer, including the real spatial/database profile, without a live provider or secret. No GitHub-hosted run has yet occurred, so no cloud-run duration, artifact, branch-protection, or SonarQube quality-gate result is claimed.

### Interpretation and limitation

Introducing this gate early is a lean DevOps improvement because a regression can be rejected at the feature-to-`develop` pull request rather than discovered only at release time. It does not begin Phase 3: the Phase 2 exit still requires complete fixture fulfilment, result review/map markers, diagnostics, and the missing browser evidence. CI green is evidence that the currently implemented tests pass—not that all P0 acceptance criteria, external provider behaviour, accessibility, deployment, security hardening, or performance requirements have passed.

SonarQube Cloud is intentionally optional until an owner creates the project and provides its exact identifiers/token. Requiring a skipped or unverified analysis would create a misleading control. The baseline required status remains the credential-free CI job.

### Impact and next action

Push this feature branch, open a pull request to `develop`, and inspect the first hosted `Continuous Integration / Verify` run before requiring that status in branch protection. Then create/configure the SonarQube Cloud project, store only `SONAR_TOKEN` as a secret and the exact project/organisation identifiers as variables, inspect its first successful analysis, and only then decide whether to require its quality gate. Continue `DEV-06` through test-first slices; add browser, live, deployment, and performance gates only when their corresponding evidence exists.

## LOG-2026-11-11-08 — First hosted CI and SonarQube Cloud quality gate passed

**Phase/task:** Owner-approved quality infrastructure — `CI-01` enforcement pending; `SON-01` completed\
**Specification trace:** `QR-01` to `QR-05`, `QR-07`, `QR-12`, `QR-14`, `QR-16`\
**Thesis theme:** CI evidence, TDD regression protection, static analysis, quality gates, and evidence limits\
**Environment:** GitHub feature pull request from `feature/ci-quality-gates` to `develop`; GitHub-hosted Actions; .NET SDK configured from `global.json`; disposable PostGIS CI profile; SonarQube Cloud project bound to GitHub with repository `SONAR_TOKEN` secret and project/organisation variables; no deployment, live Copernicus configuration, Hetzner action, or public endpoint

### Question or hypothesis

Can the newly defined CI contract and SonarQube Cloud quality gate run successfully against the actual feature pull request, independently of the local preflight result?

### Method or change

The feature branch was pushed and a pull request to `develop` was opened. The GitHub Actions CI workflow ran both for the feature push and for the pull request. The project owner configured the SonarQube Cloud project with `SONAR_TOKEN` as a repository secret and the exact project and organisation identifiers as repository variables. The recorded analysis route was the scanner-based GitHub Actions workflow.

### Evidence

- GitHub reported successful `Continuous Integration / Verify` runs for both `push` and `pull_request` events.
- The `SonarQube Cloud / Analyze` GitHub Actions job completed successfully. Its job steps show full-history checkout, Java/.NET setup, SonarScanner for .NET installation, scanner begin/end, solution build, and default offline test coverage collection.
- `SonarCloud Code Analysis` reported `Quality Gate passed` on the pull request.
- The pull request showed no conflict with `develop` and all five reported checks succeeded. The owner observed these results directly in GitHub Actions and the pull-request checks view.

### Observed result

The first hosted runs confirm that the CI definition is executable outside the local machine and that SonarQube Cloud receives the scanner analysis, coverage input, and returns a passed quality-gate status to the pull request. The test-first delivery routine is now documented as the mandatory process for future slices.

### Interpretation and limitation

This is quality-infrastructure evidence, not evidence that every product acceptance scenario has passed. The CI PR itself is mainly workflow/documentation work, so it proves scanner and quality-gate integration rather than a broad new C# feature's changed-code findings. GitHub branch protection has not yet been configured to require the observed statuses; until that configuration is active, the gate is a documented manual merge rule. No CD, image publication, deployment, live-provider test, browser test, performance result, or security assessment beyond SonarQube Cloud's static analysis is claimed.

### Impact and next action

Merge the verified CI PR into `develop`, configure required status checks for `Continuous Integration / Verify` and `SonarCloud Code Analysis`, then start the next feature branch from updated `develop`. The next ready product slice remains the narrow success branch of `DEV-06`: derive persisted result provenance from the immutable selected-offer snapshot, prove it with test-first domain/integration coverage, and defer protected result rendering and simulated markers to later slices.

## LOG-2026-11-11-09 — CI trigger policy deduplicated after observed PR feedback

**Phase/task:** Owner-approved quality infrastructure — `CI-01` trigger-policy refinement; `SON-01` remains completed\
**Specification trace:** `QR-01` to `QR-05`, `QR-07`, `QR-12`, `QR-14`, `QR-16`\
**Thesis theme:** Lean DevOps feedback, CI evidence, quality gates, and evidence discipline\
**Environment:** GitHub pull request #9 from `feature/ci-trigger-dedup` to `develop`; GitHub-hosted Actions; existing repository SonarQube Cloud configuration; no deployment, live Copernicus configuration, Hetzner action, or public endpoint

### Question or hypothesis

Can the redundant feature-push verification run be removed while preserving the independent pull-request CI and Sonar quality gates, plus verification of the resulting `develop` or `main` commit?

### Method or change

`ci.yml` was changed from an all-branch push trigger to pushes on `develop` and `main` only, while retaining pull requests targeting those branches and manual dispatch. SonarQube Cloud remains a separate workflow for trusted pull requests and pushes to `develop` or `main`. It must remain separate because it performs scanner-instrumented build/coverage analysis; its published `SonarCloud Code Analysis` status is the canonical quality-gate check rather than a scanner job that polls for the same result.

The delivery routine and CI profile were reconciled to say that feature branches receive hosted feedback when the pull request opens or updates, not from a duplicate feature-branch push run.

### Evidence

- Pull request #9 reported successful `Continuous Integration / Verify` and `SonarQube Cloud / Analyze` workflow checks.
- The same pull request reported successful `SonarCloud Code Analysis`; the quality gate passed.
- The merge commit on `develop` ran the expected CI and SonarQube Cloud push checks, both successfully.
- GitHub CLI read the completed PR/check state after authentication with repository and workflow access; no deployment, live-provider, or browser result was run.

### Observed result

One pull-request revision now has two required workflow runs: core CI and SonarQube Cloud analysis. The Sonar quality-gate status is an additional published check, not a third CI workflow. The resulting `develop` commit is independently re-verified after merge.

### Interpretation and limitation

This reduces avoidable hosted feedback duplication without weakening the actual test or code-quality contract. It does not reduce the inherent Sonar scanner work, make branch protection active, prove a deployment, or mean that unimplemented browser, live-provider, performance, or product acceptance work has passed.

### Impact and next action

Future feature work follows the revised routine: local checks, feature PR to `develop`, one CI workflow plus one Sonar workflow, then a separate verified release PR to `main`. Configure branch protection to require `Continuous Integration / Verify` and `SonarCloud Code Analysis` before marking `CI-01` complete. Continue `DEV-06` with protected result review after the successful-result persistence slice is integrated.

## LOG-2026-11-11-10 — PostGIS TCP readiness removes bootstrap race

**Phase/task:** Owner-approved quality infrastructure — `CI-01` test-profile reliability refinement\
**Specification trace:** `QR-01` to `QR-05`, `QR-07`, `QR-16`\
**Thesis theme:** Reproducible integration testing, CI reliability, and evidence-led defect correction\
**Environment:** Local macOS workspace; Docker Compose disposable `postgis/postgis:17-3.6` profile; .NET SDK `10.0.402`; loopback-only test connection; no deployment, live provider, Hetzner action, public endpoint, or production configuration

### Question or hypothesis

Can the test profile's readiness probe be made to wait for the final TCP PostgreSQL listener, rather than an earlier Unix-socket bootstrap server, so an immediate PostGIS integration run is reliable?

### Method or change

The original `pg_isready` health check used the container's default Unix socket. During image initialisation, that socket accepted connections before the entrypoint completed PostGIS setup and restarted the final TCP server; an immediate host-side Npgsql connection then received an `EndOfStreamException`. The health check now explicitly probes `127.0.0.1:5432` over TCP. The public binding remains the isolated `127.0.0.1:54329` test port.

### Evidence

- A clean profile startup previously reported healthy while Npgsql opened the host connection too early; all `20` tagged Infrastructure tests failed before assertions with a transient stream-read error.
- Container logs showed the health probe accepting the Unix socket during the bootstrap phase and a subsequent PostgreSQL restart.
- From a clean `down -v`, the TCP probe caused `docker compose ... up --wait` to wait for final network readiness.
- The immediately following tagged suites passed: Infrastructure `20` passed, `0` failed, `0` skipped; Web `11` passed, `0` failed, `0` skipped.
- The disposable container, network, and test-only volume were removed after verification.

### Observed result

The PostGIS profile now treats readiness as host-relevant TCP availability. The documented CI `up --wait` step can start its tagged integration suites without relying on an accidental delay after container creation.

### Interpretation and limitation

This is a test-harness/CI reliability correction, not production database, deployment, load, high-availability, performance, or security evidence. It proves one local clean-start sequence and preserves the test-only loopback boundary; hosted CI remains the independent next verification layer.

### Impact and next action

Merge the small readiness correction through the normal feature PR and inspect its CI/Sonar results. Rebase the pending `DEV-06` successful-result feature onto that updated `develop`, then open it for the next product review. Continue with protected result review only after the successful-result persistence slice is integrated.

## LOG-2026-11-11-11 — Sonar coverage contract includes real PostGIS tests

**Phase/task:** Owner-approved quality infrastructure — `CI-01`, `SON-01` coverage-contract correction\
**Specification trace:** `QR-01` to `QR-05`, `QR-07`, `QR-16`\
**Thesis theme:** Test coverage, CI reliability, and evidence-led quality-gate correction\
**Environment:** GitHub feature pull request #11 and local macOS workspace; GitHub-hosted Actions configuration; .NET SDK `10.0.402`; loopback-only disposable `postgis/postgis:17-3.6` profile; no live provider, deployment, Hetzner action, public endpoint, or production credential

### Question or hypothesis

Does the SonarQube Cloud quality gate measure all currently implemented production paths when some of their meaningful tests are intentionally tagged for the explicit PostGIS profile?

### Method or change

The successful-result feature's ordinary CI job ran the default suite and the tagged Infrastructure/Web PostGIS categories, but the Sonar scanner workflow collected OpenCover only from the default suite. The quality gate therefore received no coverage for production lines proven only by tagged database tests. The Sonar workflow was changed to start the same disposable profile after its offline coverage run, execute the two tagged categories with OpenCover collection, verify reports across `TestResults`, collect safe diagnostics on failure, and always tear the disposable profile down. The quality-gate threshold and production-code scope were not weakened.

### Evidence

- Existing feature PR #11: core CI passed while `SonarCloud Code Analysis` reported `64.2%` coverage on new code against the configured `80%` requirement.
- Cause inspection: [`sonarqube-cloud.yml`](../../.github/workflows/sonarqube-cloud.yml) originally collected only `TestResults/sonarqube`; the relevant successful-result tests use `Category=PostGIS`.
- Correction: [`sonarqube-cloud.yml`](../../.github/workflows/sonarqube-cloud.yml), [CI verification profile](../testing/ci-pipeline.md), and [test strategy](../testing/test-strategy.md).
- Local workflow-equivalent verification: formatting and a Release `--warnaserror` build passed; the default coverage run passed (Domain `57`, Infrastructure `16` with `19` expected PostGIS skips, Web `56` with `11` expected PostGIS skips); the explicit tagged runs then passed (Infrastructure `19`, Web `11`) and produced OpenCover reports in all three Sonar result roots.
- AI assistance and independent verification: AI identified the coverage-path discrepancy; the workflow commands were independently run locally against the disposable profile before the hosted PR. No threshold reduction, source exclusion, or fabricated coverage result was used.

### Observed result

The cause of the failed gate is a coverage-collection gap, not a failed product test or compiler error. The revised local commands complete successfully and emit the reports matched by the scanner's existing glob. Its final hosted quality-gate result is not claimed by this entry.

### Interpretation and limitation

This preserves the test-first contract: fixture tests remain fast and default, while the explicit persistence boundary supplies coverage where it is the only meaningful proof. The scanner still performs necessary work separate from core CI, so the correction does not restore duplicate feature-push triggers. It does not prove browser, live-provider, deployment, performance, or branch-protection enforcement.

### Impact and next action

Run the correction through its own feature PR. If core CI, the scanner, and the published quality gate pass, merge it into `develop`, rebase PR #11 onto that commit, and use its rerun to verify the successful-result slice before beginning protected result review.
## LOG-2026-11-11-12 — Fixture success result preserves selected-offer provenance

**Phase/task:** Phase 2 `DEV-06B` fixture success/result-persistence slice\
**Specification trace:** `US-03` AC1; `US-05` AC2; `US-07` AC1; `FR-04`, `FR-05`, `FR-08` to `FR-10`; `QR-01`, `QR-02`, `QR-03`, `QR-07`\
**Thesis theme:** TDD, safe fixture contracts, provenance integrity, integration-quality evidence, and limitation-aware delivery\
**Environment:** Local Git feature branch; .NET SDK `10.0.402`; xUnit, EF Core/Npgsql/PostGIS, and embedded versioned fixtures; ordinary offline regression plus an explicit loopback-only disposable PostGIS profile; no browser, live provider, satellite imagery, payment provider, GitHub-hosted run for this change, deployment, Hetzner action, public endpoint, or production configuration

### Question or hypothesis

Can one queued fixture investigation complete through `Acquiring -> Processing -> Succeeded`, persist exactly one safe result, and preserve source mode, source identifier, and acquisition time from the immutable offer selected at checkout rather than from generic success-outcome JSON?

### Method or change

The slice began with a domain test referring to the missing result type and success-transition methods. Its intentional compile-red state established the new lifecycle contract before implementation. The domain model then gained a guarded `Processing` transition and a single `InvestigationResult` attached only when processing completes successfully. The result is keyed by its investigation ID, so one deterministic fixture result ID is not incorrectly treated as globally unique across separate orders.

The processor resolves trusted `outcome-success-s1` metadata for the opaque result ID, preview reference, simulated summary, and marker-set ID. Its PostGIS test intentionally links that outcome to the distinct `offer-fixture-s2-001` snapshot. The outcome JSON describes `fixture-s1-dk-001` at `2024-09-17T05:43:21Z`; the selected offer instead records `fixture-s2-dk-001` at `2024-09-19T10:15:00Z`. The processor loads the purchase order, takes provenance only from its selected-offer snapshot, saves one result, and ignores a repeated sequential delivery.

### Evidence

- Initial domain red state: `CS0103`/`CS1061` for the absent result type, success transition, and result navigation.
- Fast domain suite after implementation: `58` passed, `0` failed, `0` skipped.
- Focused result-model and worker/PostGIS tests: `4` passed, `0` failed, `0` skipped.
- `dotnet format DarkVessels.sln --verify-no-changes --no-restore` completed without changes.
- Release build with `--warnaserror`: `0` warnings, `0` errors.
- Final default offline suites: Domain `58` passed; Infrastructure `17` passed and `20` explicit PostGIS tests skipped; Web `56` passed and `11` explicit PostGIS tests skipped; all had `0` failures.
- Explicit disposable PostGIS suites, run sequentially: Infrastructure `20` passed and Web `11` passed; both had `0` failures/skips.
- The loopback-only PostGIS container, network, and disposable test volume were removed after verification.

### Observed result

The success processor persisted one `Succeeded` investigation result with the trusted fixture preview and simulated metadata. Its source mode, source identifier, and acquisition time matched the selected Sentinel-2 offer snapshot rather than the intentionally different Sentinel-1 values in the shared outcome descriptor. A second sequential delivery found no queued investigation and created no second result.

### Interpretation and limitation

This is a local domain and real-PostGIS proof of one successful fixture outcome, not a user-visible result journey. The processor is not a hosted worker and does not claim work atomically or prove concurrent delivery. It does not execute failed outcomes, expose a protected result route/page, render a preview or simulated markers, measure performance, contact Copernicus, or prove a browser, hosted CI result for this branch, deployment, or Hetzner operation. The persistence profile still uses `EnsureCreatedAsync`; no migration is claimed.

### Impact and next action

`DEV-06` remains in progress. The next product slice should expose the persisted result through a protected Buyer-own/Analyst-same-organisation read boundary before adding result-map marker rendering. Failed-outcome normalisation, hosted-worker claiming, browser evidence, live integration, and deployment remain separate work.

## LOG-2026-11-11-13 — Protected fixture result review and preview proven

**Phase/task:** Phase 2 `DEV-06C` protected fixture-result review\
**Specification trace:** `US-07` AC1–3; `FR-08` to `FR-10`, `FR-21`; `QR-01`, `QR-03`, `QR-11`, `QR-12`, `QR-14`\
**Thesis theme:** TDD, access control, safe result presentation, fixture evidence, and integration quality\
**Environment:** Local Git feature branch and GitHub PR `#14`; .NET SDK `10.0.402`; xUnit; Razor Pages; EF Core/Npgsql/PostGIS; embedded fixture SVG; ordinary offline regression plus an explicit loopback-only disposable PostGIS profile; hosted Core CI and SonarQube Cloud analysis/quality-gate runs; no browser execution, live provider, payment provider, deployment, Hetzner action, public endpoint, or production configuration

### Question or hypothesis

Can a completed fixture result be shown only to its owning Buyer or same-organisation Maritime Analyst, including selected AOI/date context, provenance, elapsed time, and a preview, without disclosing customer data, raw fixture storage references, or simulated marker identifiers?

### Method or change

The slice began with ordinary Web tests for `/results/{orderId}` and `/results/{orderId}/preview`. Before implementation, all four route tests failed because neither route existed; the new real-PostGIS materialisation test also failed because `PurchaseOrderReadService` loaded an investigation without its one-to-one result. The order query now includes the result only after its existing Buyer-own/Analyst-same-organisation predicate.

The result page first reads the visible order, requires `Succeeded` plus a result, then reuses the visible-selection read boundary for AOI/date context. It renders a narrow view model containing only status, source mode, collection, source identifier, acquisition time, selection bounds/dates, elapsed time, and the safe simulated summary. The preview is served by a separate route that repeats order authorisation and resolves the one known opaque fixture reference from an embedded SVG resource. Neither page serializes the opaque `fixture://` value, result ID, marker-set identifier, order owner, organisation, or confirmation identifier.

### Evidence

- Initial ordinary Web red state: four result-route tests returned `404`; the expected handler/service calls did not occur.
- Initial real-PostGIS red state: `PurchaseOrderReadServiceTests.FindVisibleAsync_WhenBuyerOrSameOrganisationAnalystReadsSucceededOrder_MaterializesItsResult` found a null result because the nested navigation was not loaded.
- Focused ordinary Web result tests after implementation: `4` passed, `0` failed, `0` skipped; the Platform Operator is redirected to access denied for both result and preview routes before either customer-read service is called.
- Focused real PostGIS result-route tests after implementation: `2` passed, `0` failed, `0` skipped; both the Buyer-own and same-organisation Analyst received `200` pages and SVG previews, while same-organisation unowned Buyer, cross-organisation Buyer, and unknown-order requests received the same safe `404` from both routes.
- Release formatting verification completed without changes; Release build with `--warnaserror` reported `0` warnings and `0` errors.
- Final default offline suites: Domain `58` passed; Infrastructure `17` passed and `21` explicit PostGIS tests skipped; Web `60` passed and `13` explicit PostGIS tests skipped; all had `0` failures.
- Explicit disposable PostGIS suites: Infrastructure `21` passed and Web `13` passed; both had `0` failures/skips. The container, network, and test-only volume were removed after verification.
- AI assistance and independent verification: AI assisted test/design review; an independent review prompted negative preview-route coverage, which was added and passed. Local compiler, formatter, default suite, and real PostGIS results above were run independently; no raw preview reference, marker identifier, or coverage threshold was suppressed.
- Hosted PR evidence: the first `SonarCloud Code Analysis` publication found an exact floating-point comparison and gave new code a `C` reliability rating even though Core CI and the scanner workflow passed. The branch replaced that comparison with exact `TimeSpan` equality and resolved two accompanying maintainability findings; the rerun passed Core CI, Sonar analysis, and the published SonarCloud quality gate before PR `#14` merged to `develop`.

### Observed result

The authorised result page rendered `Succeeded`, selected-offer provenance, AOI/date context, a three-second fixture processing duration, and an explicitly simulated summary. The separately authorised preview endpoint returned the embedded SVG as `image/svg+xml` to both permitted roles; the Platform Operator was redirected to access denied before any customer read. Same-organisation non-owner, cross-organisation Buyer, and unknown-order requests produced indistinguishable safe `404` responses from both routes. The response tests found no owner/organisation, `fixture://` reference, result ID, or marker-set ID.

### Interpretation and limitation

This is a fixture-mode, local test-host proof of one protected result-review boundary, independently gated by the recorded hosted PR checks. It does not prove a browser-rendered map or accessibility experience, result-marker rendering, normalised failed outcomes, a live preview/provider, general preview storage, atomic worker claiming, migrations, performance, deployment, or Hetzner operation. The embedded fixture SVG is a fixed safe asset, not a production image-storage design.

### Impact and next action

PR `#14` passed Core CI and the SonarQube Cloud quality gate, then merged to `develop`. `DEV-06` remains in progress while fixture failures are normalised; keep result-map markers as the separately scoped `DEV-07` slice after the remaining terminal lifecycle path is safe.

## LOG-2026-11-11-14 — Fixture failure normalisation proven without result leakage

**Phase/task:** Phase 2 `DEV-06D` normalised fixture-failure lifecycle\
**Specification trace:** fixture-only terminal-classification portions of `US-04` AC4 and `US-05` AC1–2; `FR-04`, safe-classification portion of `FR-11`, `FR-09`; `QR-01`, `QR-03`, `QR-05`, `QR-08`, `QR-12`, `QR-14`, `QR-16`\
**Thesis theme:** TDD, safe failure classification, lifecycle persistence, ownership, and integration quality\
**Environment:** Local Git feature branch; .NET SDK `10.0.402`; xUnit; EF Core/Npgsql/PostGIS; embedded versioned fixture outcomes; ordinary offline regression plus an explicit loopback-only disposable PostGIS profile; no real provider payload, credential, browser execution, hosted CI result for this branch, deployment, Hetzner action, public endpoint, or production configuration

### Question or hypothesis

Can each supported deterministic fixture failure be classified before persistence so an investigation reaches a terminal `Failed` state with only a normalised category and safe message code, creates no result or preview, and cannot leak a successful-result route to an authorised owner?

### Method or change

The domain test was written first against a missing `FailureCategory` and an intended `MarkFailed` overload. The first run was deliberately compile-red. `Investigation` now requires nonblank category and safe-code values before an active investigation can become `Failed`, and records both alongside its terminal timestamp. The persistence mapping bounds the category to the same limited shape as the existing safe code.

The existing embedded outcome catalogue already validates the six fixture failure descriptors. Its test coverage now names all six category/code pairs. The processor resolves a trusted `Failed` descriptor only after entering `Acquiring`, records its category/code, saves no `InvestigationResult`, and sees no queued work on a repeat delivery. The focused real-PostGIS test began red because `failure-timeout` was intentionally unsupported; it then passed after the narrow processor branch was added.

The protected order page continues to render an authorised terminal `Failed` status. Result and preview routes remain success-only: a failed order receives the same safe `404` boundary and does not invoke selection or preview resolution. This is verified both with ordinary recording doubles and a persisted PostGIS order.

### Evidence

- Initial domain red state: `CS1739`, `CS1061`, and `CS1501` showed that neither a failure category nor the required failure-details transition existed.
- Initial real-PostGIS worker red state: `FixtureInvestigationProcessor` threw `InvalidOperationException: Unsupported fixture outcome 'failure-timeout'`.
- Focused green evidence: Domain lifecycle tests `8` passed; outcome-catalogue tests `9` passed; fixture-worker PostGIS tests `3` passed; ordinary result/order-route tests `8` passed; persisted PostGIS result-route tests `3` passed. All had `0` failures.
- Release formatting verification completed without changes; Release build with `--warnaserror` reported `0` warnings and `0` errors.
- Final default offline suites: Domain `61` passed; Infrastructure `22` passed and `22` explicit PostGIS tests skipped; Web `62` passed and `14` explicit PostGIS tests skipped; all had `0` failures.
- Explicit disposable PostGIS suites: Infrastructure `22` passed and Web `14` passed; both had `0` failures/skips. The container, network, and test-only volume were removed after verification.
- Independent review found no functional or privacy blocker and confirmed the scope distinction between fixture-safe normalisation and still-deferred raw-provider redaction, retries, human-readable message UI, operations, live acquisition, and markers.

### Observed result

The `failure-timeout` fixture persisted `Failed`, `timeout`, and `source_request_timed_out` with deterministic acquiring and terminal timestamps, while `InvestigationResults` remained empty. A second delivery returned `false`. The catalogue test verified equivalent typed normalisation for provider-unavailable, request-rejected, timeout, authentication/configuration, rate-limited, and malformed-response descriptors. A visible failed order rendered `Failed`, while its result and preview URLs returned safe `404` responses with no preview, result, category, or code.

### Interpretation and limitation

This is a deterministic fixture and local PostGIS proof of normalised failure persistence and non-disclosure. The fixture descriptors themselves contain no raw provider payload or secret-like input, so it does **not** prove full provider/log redaction required by `AT-LIVE-04`; it also does not implement retry policy, a human-readable safe-message catalogue/UI, correlated operator records, live acquisition, atomic worker claiming, browser evidence, migrations, deployment, or Hetzner operation.

### Impact and next action

Open the feature PR to `develop`, require the existing CI and Sonar checks, and merge only when they pass. The remaining `DEV-06` terminal paths are now safe at the current fixture boundary; implement the separately scoped, clearly labelled fixture result markers as `DEV-07` next.

## LOG-2026-11-11-15 — Safe simulated result-marker contract proven

**Phase/task:** Phase 2 `DEV-07` clearly labelled fixture result markers\
**Specification trace:** `US-14` AC1–3; `FR-24`; `QR-01`, `QR-11`, `QR-15`\
**Thesis theme:** TDD, fixture integrity, safe presentation boundaries, and integration quality\
**Environment:** Local Git feature branch; .NET SDK `10.0.402`; xUnit; ASP.NET Core Razor Pages; EF Core/Npgsql/PostGIS; embedded versioned GeoJSON; ordinary offline Web/test-host checks; explicit loopback-only disposable PostGIS profile; deterministic Node VM client-script execution with LCOV; GitHub Actions and SonarQube Cloud PR verification at `216321a`; no browser automation, live provider, deployment, Hetzner action, public endpoint, or production configuration

### Question or hypothesis

Can an authorised successful fixture result display its known map markers through a small safe presentation model while preventing a live, unknown, mismatched, queued, failed, or unauthorised result from fabricating a vessel-detection claim or disclosing fixture internals?

### Method or change

The fixture-marker catalogue test was introduced first. Its initial compile-red state showed that no marker catalogue or trusted fixture-marker namespace existed. The first ordinary result-route test was then red: eligible pages contained neither a result-map data attribute nor a safe fallback. A persisted PostGIS result-map assertion also began red because the existing seed used a synthetic `fixture-result-review` ID while `markers.geojson` deliberately belongs only to `fixture-result-s1-success`.

`FixtureResultMarkerCatalog` now loads `markers.geojson` as an embedded resource, validates the v1 manifest reference, a nonempty GeoJSON `FeatureCollection`, unique feature IDs, exact simulated-demo labels, `isSimulated: true`, `Point` geometry, and finite WGS84 coordinates. It resolves markers only when a persisted successful result has exact `fixture` source mode, canonical result ID, and marker-set ID values. It returns only marker ID, latitude, longitude, and label; it does not expose lookup metadata. The synthetic test seeds were corrected to use the canonical fixture result ID where they intend to represent an eligible marker result.

The protected result page converts only those safe values to a data attribute for a read-only Leaflet map. The visible legend and popup label say `Simulated demo marker` and explicitly state that markers are not vessel detections. The client script revalidates JSON shape, unique IDs, fixed label, finite WGS84 values, and uses a DOM text node for the popup rather than HTML interpolation. Empty catalog results show a safe no-marker state. Result access control remains unchanged: the map is reached only after the existing protected order/result and selection reads.

The first hosted quality gate found `70.3%` coverage on new code and `11.4%` duplicated lines on new code, below the established `80%`/`3%` thresholds. The repair deliberately kept those thresholds unchanged: shared embedded-fixture JSON primitives replaced copied parser code; a shared read-only Leaflet bootstrap replaced copied map setup; malformed manifest/marker cases expanded the fail-closed catalogue tests; and a locked Node VM test now executes the read-only map scripts and emits LCOV for SonarQube Cloud. This Node proof uses fake DOM/Leaflet objects and therefore remains distinct from browser acceptance evidence.

The first LCOV repair generated the report but the .NET scanner could not resolve its paths when the report setting was inherited by every solution module. The final repair normalised each `SF:` entry to an absolute checkout path, attached `sonar.javascript.lcov.reportPaths` to the Web project that owns the static scripts, and used `npm ci --ignore-scripts` because the locked client-test tooling has no install-time build requirement. No quality threshold, source/coverage exclusion, or issue acceptance was used to obtain a pass.

### Evidence

- Initial compile-red catalogue state: `CS0234` and `CS0246` confirmed that the marker-catalogue namespace and type did not exist.
- Initial ordinary HTTP red state: four result-map assertions failed because the page had neither `result-map` nor `result-map-unavailable` markup.
- Initial persisted PostGIS red state: the protected result page had no marker map because the test seed's synthetic result ID did not match the trusted marker contract.
- Initial hosted quality-gate evidence: PR `#16` passed Core CI and the scanner job, but published `SonarCloud Code Analysis` reported `70.3%` coverage on new code and `11.4%` duplicated lines on new code; no quality threshold, exclusion, or source scope was weakened.
- Focused green evidence after the repair: fixture-marker catalogue tests `17` passed; combined ordinary result/selection map tests `12` passed; focused persisted result-map PostGIS test remained `1` passed; all had `0` failures. `npm run test:client:coverage` emitted LCOV with `23/23` lines and `3/3` branches for the shared map helper, `50/50` and `22/22` for the result-map script, and `56/56` and `27/28` for the selection-review map script.
- Release formatting verification completed without changes; Release build with `--warnaserror` reported `0` warnings and `0` errors.
- Final default offline suites: Domain `61` passed; Infrastructure `39` passed and `22` explicit PostGIS tests skipped; Web `66` passed and `14` explicit PostGIS tests skipped; all had `0` failures.
- Explicit disposable PostGIS suites: Infrastructure `22` passed and Web `14` passed, both with `0` failures/skips. The disposable profile was torn down with `docker compose -f compose.test.yml --profile integration down -v` after verification.
- Final hosted repair evidence: PR `#16` revision `216321a` passed `Continuous Integration / Verify`, `SonarQube Cloud / Analyze`, and the published `SonarCloud Code Analysis` quality gate. The scanner imported `TestResults/javascript/lcov.info` without an unresolved-path warning; the published gate reported `91.4%` coverage and `0.0%` duplication on new code with `0` security hotspots. The workflow retained its 14-day Sonar coverage artifact.
- The passed gate still reports four visible non-gate issues (test-data typing, the Node test-file rule, a `GeneratedRegex` suggestion, and `role="img"` accessibility guidance). They were neither suppressed nor marked accepted; they remain explicit follow-up quality work.

### Observed result

The canonical fixture result received exactly `marker-demo-001` at latitude `56.004`, longitude `10.003` and `marker-demo-002` at latitude `56.006`, longitude `10.007`, each labelled `Simulated demo marker`. The HTML test parsed the narrow marker JSON and verified that it contained none of the result ID, marker-set ID, opaque preview reference, owner, or organisation. A live source mode, unknown result ID, or unknown marker-set ID produced no map data; queued and failed result routes remained safe non-result paths. The persisted buyer and same-organisation analyst result route retained its protected status while rendering the same safe map contract.

### Interpretation and limitation

This is fixture-only, server/HTTP, local PostGIS, and deterministic Node client-script evidence for a simulated-map presentation contract. It proves neither JavaScript execution in a browser, Leaflet/tile availability, popup interaction, keyboard or assistive-technology use, visual layout, live vessel detection, live provider data, real detection validation, raw-provider payload/log redaction, retry policy, operational diagnostics, migrations, deployment, or Hetzner operation. The Node script checks are defensive client-unit checks, not browser evidence.

### Impact and next action

`DEV-07` is complete as a functional fixture slice. Its feature PR passed the established Core CI and SonarQube Cloud checks and may move only to `develop`. The project owner retains the deliberate decision of when accumulated `develop` work is released to `main`; the next planned implementation slice is `DEV-08A` safe operator diagnostics and correlated lifecycle evidence. Health/readiness remains a later slice because a real worker heartbeat and testable dependency probe do not yet exist.

## LOG-2026-11-11-16 — Correlated redacted operator lifecycle record proven

**Phase/task:** Phase 2 `DEV-08A` safe correlated lifecycle evidence (first part of `DEV-08`)\
**Specification trace:** `US-09` AC1; `FR-14`; `FR-23`; `QR-01`, `QR-10`, `QR-12`, `QR-14`\
**Thesis theme:** TDD, observability, least-privilege access, redaction-by-projection, and integration quality\
**Environment:** Local Git feature branch; .NET SDK `10.0.402`; xUnit; ASP.NET Core Identity/Razor Pages; EF Core/Npgsql/PostGIS; explicit loopback-only disposable PostGIS profile; deterministic fixture lifecycle; local Release CI-shaped checks; hosted GitHub Actions and SonarQube Cloud PR `#17` evidence at code revision `35405b5`; no live provider, raw provider diagnostic payload, credential, browser automation, hosted worker, deployment, Hetzner action, public endpoint, or production configuration

### Question or hypothesis

Can a Platform Operator inspect one opaque correlated fixture investigation timeline while all customer-facing and source-internal fields remain absent, and while Buyer, Maritime Analyst, anonymous, and unknown-record requests remain safely bounded?

### Method or change

The first domain test was written against a missing `InvestigationEvent` type and an intended opaque correlation ID. Its deliberate compile-red state (`CS0246`) established the minimal lifecycle-event contract before implementation. A second real-PostGIS test then began compile-red because the `Operations` namespace and `OperationalRecordReadService` did not exist. The protected web-route test began red after its fixture import was corrected: the authenticated operator received `404` rather than the expected `200`, and anonymous access received `404` rather than an authentication challenge because no route existed.

Checkout now creates a distinct opaque correlation ID with the investigation. Persisted checkout investigations append immutable events for queued, acquiring, processing, succeeded/no-data/failed transitions. Each event stores only its internal foreign key and sequence plus correlation ID, UTC timestamp, state, source mode, normalised failure category, and safe message code. The worker loads the event collection before changing a tracked investigation and now receives its processing timestamp through `TimeProvider`, so the added lifecycle transition remains deterministic.

`OperationalRecordReadService` authorises only `PlatformOperator` and queries `InvestigationEvents` directly, projecting only correlation ID and the event fields allowed above. It does not query or materialise purchase orders, selections, offers, results, fixtures, users, or organisations. The new `/operations/{correlationId}` Razor Page repeats the role boundary, obtains a trusted requester from the existing claims factory, renders a fixed safe table, and has no browse/list route. The service and page treat an unknown correlation as a safe `404`.

### Evidence

- Initial domain red state: `CS0246` confirmed `InvestigationEvent` was absent. Initial service red state: `CS0234`/`CS0246` confirmed no operations read boundary existed. Initial protected-route red state: the known operator request returned `404` instead of `200` and the anonymous request did not challenge because the route was absent.
- Focused green evidence: `OperationalRecordReadServiceTests` `2` passed against real PostGIS; `OperationalRecordDetailsPostGisTests` `2` passed against real PostGIS. They prove ordered queued/acquiring/processing/failed events, only the safe field contract, exact absent sensitive sentinels, operator `200`, anonymous login challenge, Buyer/Analyst access-denied redirect, and safe unknown-record `404`.
- Regression finding and repair: the full real-PostGIS infrastructure suite initially found one existing successful-worker test had a two-value deterministic clock sequence although the new `Processing` event consumes a third timestamp. The test was corrected to provide the explicit processing timestamp; this was a test-fixture adaptation, not a production retry or timing change.
- Domain suite: `62` passed, `0` failed. Additional offline boundary tests: the empty correlation is rejected before database access and malformed authenticated claims yield `Forbid` without a read-service call.
- Release formatting verification completed without changes; the Release build with `--warnaserror` reported `0` warnings and `0` errors. `npm run test:client` passed.
- Final default offline Release suites: Domain `62` passed; Infrastructure `40` passed and `24` explicit PostGIS tests skipped; Web `68` passed and `16` explicit PostGIS tests skipped; all had `0` failures.
- Exact disposable PostGIS Release categories: Infrastructure `24` passed and Web `16` passed, both with `0` failures/skips. The test-only container and network were removed with `docker compose -f compose.test.yml --profile integration down -v` after verification.
- Hosted PR evidence: PR `#17` revision `35405b5` passed `Continuous Integration / Verify`, `SonarQube Cloud / Analyze`, the published `SonarCloud Code Analysis` quality gate, and CodeRabbit. This records the first code revision; the factual-evidence documentation follow-up remains subject to the same rerun before merge.

### Observed result

For a failed fixture investigation, the authorised operator received the opaque correlation ID and a three-row queued/acquiring/failed UTC timeline with `fixture`, `timeout`, and `source_request_timed_out`. The response contained no order ID, internal investigation ID, selection ID, owner, organisation, offer ID, fixture outcome ID, source identifier, quote, AOI coordinate, preview reference, or result data. The event query has a correlation/sequence index and does not join customer tables.

### Interpretation and limitation

This is a local fixture, real-PostGIS, protected HTTP, and independently gated PR proof of the `AT-OPS-01` correlation and least-data boundary. It is not evidence that arbitrary diagnostic payloads are redacted: no raw provider payload, token-like input, application log sink, or persisted diagnostic body exists in this slice. It also does not implement `/health/live` or `/health/ready`, a database reachability probe, worker heartbeat, provider degradation signal, retry policy, concurrent worker claim, migration path, browser/accessibility proof, deployment, or Hetzner operation. The current persistence harness still uses a newly recreated disposable schema rather than migrations.

### Impact and next action

`DEV-08` remains **in progress**. The next scoped work is `AT-OPS-02`: introduce a deliberately narrow diagnostic/redaction seam and prove inert secret-like values cannot enter operational or user-visible output. Health/readiness (`AT-OPS-03`) follows only after a real worker heartbeat and dependency probe are designed. The factual-evidence follow-up must pass the same PR checks before this feature merges into `develop`; the project owner alone decides when accumulated `develop` work is promoted to `main`.

## LOG-2026-11-11-17 — Controlled diagnostic redaction boundary proven

**Phase/task:** Phase 2 `DEV-08B` controlled `AT-OPS-02` redaction boundary (second part of `DEV-08`)\
**Specification trace:** `US-09` AC2; `FR-15`; `QR-01`, `QR-06`, `QR-10`, `QR-14`\
**Thesis theme:** TDD, least-data design, redaction-by-dropping, structured logging, and integration quality\
**Environment:** Local Git feature branch `feature/redact-diagnostic-output`; .NET SDK `10.0.402`; xUnit; ASP.NET Core Identity/Razor Pages; EF Core/Npgsql/PostGIS; embedded v1 fixture safe-message catalogue; captured in-memory structured logger; explicit loopback-only disposable PostGIS profile; local Release CI-shaped checks; hosted GitHub Actions and SonarQube Cloud PR `#19` evidence at revision `c74f977`; no live provider, real credential, deployed log sink, browser automation, hosted worker, deployment, Hetzner action, public endpoint, or production configuration

### Question or hypothesis

Can a deliberately controlled diagnostic containing an inert secret-like sentinel plus token- and configuration-like values be converted to one safe failure category/code/message, while the raw values cannot enter the captured structured log, durable lifecycle event, serialised operator record, or protected operator HTML?

### Method or change

The first default test was written against a missing safe-message catalogue, raw diagnostic input, diagnostic-kind enum, safe diagnostic record, and recorder. It was deliberately compile-red before the boundary existed. A second red test then required an operator-record constructor with a catalogue and a public safe message text field, proving that a code-only record could not yet resolve a human-readable allow-listed message.

`safe-errors.json` is now an embedded Infrastructure resource with an explicit generic `diagnostic_details_unavailable` fallback. `FixtureSafeMessageCatalog` validates the v1 manifest reference and the inert `redactionSentinel`, reads only the safe `messages` map, and never returns the sentinel. An unknown code maps to the fixed fallback rather than echoing input.

`SafeOperationalDiagnosticRecorder` accepts a transient `RawDiagnosticInput`, but reads only its closed `DiagnosticKind`. It drops raw payload/configuration strings; maps the kind to a fixed normalised category and safe code; resolves allow-listed safe text; applies the existing `Investigation.MarkFailed` transition; and writes an `ILogger` warning containing only correlation ID and safe fields. It never receives an exception object or passes raw input to the logger. An invalid enum value maps to the generic fallback.

The narrow operational read service still queries only lifecycle-event fields. Before it produces the public `OperationalEventView`, it resolves a non-null persisted failed code/category through the same fixed diagnostic definitions and safe-message allow-list; an untrusted stored category or code becomes the generic fallback. The operator-only Razor page now renders the safe code and safe text. Real-PostGIS test seeds use the recorder with `TEST_SECRET_SENTINEL_6F2B`, `Authorization`, `Copernicus__ClientSecret`, and `ConnectionStrings__DarkVessels`-like strings; the durable event holds only normalised fields when it enters through that recorder.

### Evidence

- Initial recorder red state: `CS0103` and `CS0246` confirmed that the safe-message catalogue, safe record, raw diagnostic boundary, diagnostic kind, and recorder did not exist. Initial read-projection red state: `CS1729` and `CS1061` confirmed that the service had no catalogue dependency and `OperationalEventView` had no safe text field.
- Focused default boundary evidence: `SafeOperationalDiagnosticRecorderTests` `4` passed with `0` failures. They prove a known timeout maps to `timeout` / `source_request_timed_out` / `The source request timed out.`, an unknown code and invalid enum map to the fixed fallback, the public safe shapes expose no raw properties, and captured rendered/structured log values omit every seeded sensitive fragment.
- Real-PostGIS and protected HTTP evidence: the Infrastructure category `25` passed and the Web category `16` passed in Release with `0` failures/skips. The persisted route test confirms the authorised operator sees only the fixed safe category/code/text and none of the raw sentinel, token header name, client-secret configuration key, or connection-string configuration key. A deliberate direct-persistence bypass test also proves an untrusted stored category/code is replaced by the generic fallback before the public projection. The disposable container, network, and volume were removed after the run.
- Release formatting verification completed without changes; Release build with `--warnaserror` reported `0` warnings and `0` errors. `npm run test:client` passed.
- Final default offline Release suites: Domain `62` passed; Infrastructure `44` passed and `25` explicit PostGIS tests skipped; Web `68` passed and `16` explicit PostGIS tests skipped; all had `0` failures.
- Hosted PR evidence: PR `#19` revision `c74f977` passed `Continuous Integration / Verify`, `SonarQube Cloud / Analyze`, the published `SonarCloud Code Analysis` quality gate, and CodeRabbit. This records the implementation revision; the factual-evidence follow-up remains subject to the same rerun before merge.

### Observed result

For the controlled timeout input, the only persisted/visible failure fields were `timeout`, `source_request_timed_out`, and `The source request timed out.` The `InvestigationEvent` JSON, public `OperationalRecordView` JSON, captured log text/state, and operator-page HTML did not contain `TEST_SECRET_SENTINEL_6F2B`, `Authorization`, `Copernicus__ClientSecret`, or `ConnectionStrings__DarkVessels`. An invalid diagnostic kind, and a deliberately persisted untrusted category/code, both produced `unclassified` plus `diagnostic_details_unavailable` and its fixed text rather than echoing raw input.

### Interpretation and limitation

This is controlled local TDD, structured-log capture, real-PostGIS, and protected HTTP evidence for `AT-OPS-02`. It demonstrates redaction-by-dropping at one explicit Infrastructure boundary; it does not demonstrate a regex scrubber, full application-wide logging policy, production sink configuration, a real external-provider payload, a real credential, exception-message handling from a provider SDK, an ordinary end-user error page, browser execution, live acquisition, retry, worker heartbeat, database/dependency readiness, migration, deployment, or Hetzner operation. The fixture sentinel is intentionally inert and is not a secret.

### Impact and next action

`DEV-08` remains **in progress**. `AT-OPS-01` and the controlled `AT-OPS-02` boundary now have local and independently gated PR evidence; `AT-OPS-03` remains next only after a real worker heartbeat and dependency probe are designed. The factual-evidence follow-up must pass the same feature-to-`develop` checks before merge. The project owner alone decides whether and when accumulated `develop` work is promoted to `main`.

## LOG-2026-11-11-19 — Anonymous state and record-access boundary proven

**Phase/task:** Phase 2 `DEV-02` access-acceptance completion\
**Specification trace:** `US-00` AC2; `FR-18`; `QR-12`\
**Thesis theme:** TDD, access control, negative-path integration testing, and evidence-led scope completion\
**Environment:** Local feature branch `feature/unauthenticated-access-matrix`; .NET SDK `10.0.402`; xUnit; ASP.NET Core Identity/Razor Pages; EF Core/Npgsql/PostGIS; explicit loopback-only disposable PostGIS profile; fixture-mode data; hosted GitHub Actions and SonarQube Cloud PR `#21` evidence at implementation revision `07ba19f`; no browser automation, live provider, deployment, public endpoint, or production credential

### Question or hypothesis

Can an unauthenticated visitor attempt every state-changing or record-view action named by `AT-AUTH-02` without reaching a page handler or durable service, and without changing any selection, order, investigation, or result record?

### Method or change

A new real-PostGIS HTTP acceptance test seeds one selection with a succeeded order, investigation, and result, then captures counts for all four persisted record types. An anonymous no-redirect client deliberately obtains a valid antiforgery token from the sign-in page before it sends a valid selection-create POST, a checkout-confirmation POST, and order/result GETs. Each response must challenge to the sign-in route, and the final four-count snapshot must equal the first.

The checkout envelope is intentionally invalid because a valid envelope is requester-bound and cannot be created for an unauthenticated visitor. The valid antiforgery token is essential: it avoids treating an antiforgery `400` as evidence of authorisation. The implementation already had the required role boundaries, so this is an acceptance-coverage completion test rather than a production-code change; it passed on its first execution.

### Evidence

- Focused explicit PostGIS test: `UnauthenticatedAccessPostGisTests.ProtectedActions_WhenAnonymous_AreChallengedWithoutChangingPersistedRecords` passed `1`, failed `0`.
- Release formatting verification completed without changes; the Release build with `--warnaserror` reported `0` warnings and `0` errors.
- Final default offline Release suites: Domain `62` passed; Infrastructure `44` passed and `25` explicit PostGIS tests skipped; Web `68` passed and `17` explicit PostGIS tests skipped; all had `0` failures.
- Exact disposable PostGIS Release categories: Infrastructure `25` passed and Web `17` passed, both with `0` failures/skips. `npm run test:client` passed.
- The disposable loopback-only container and network were removed after verification; no deployment, live-provider, or browser result is claimed.
- Hosted PR evidence: PR `#21` implementation revision `07ba19f` passed `Continuous Integration / Verify`, `SonarQube Cloud / Analyze`, the published `SonarCloud Code Analysis` quality gate, and CodeRabbit. The factual-evidence documentation follow-up remains subject to the same PR rerun before merge.
- AI assistance and independent verification: AI assisted in identifying the narrow acceptance matrix and reviewing the test. The focused proof, formatter, Release build, complete default suites, explicit PostGIS categories, and client test were independently executed locally.

### Observed result

The anonymous selection-create POST, checkout-confirmation POST, order GET, and result GET each returned the sign-in challenge before their handlers ran. The persisted selection, purchase-order, investigation, and investigation-result counts were identical before and after the four attempts.

### Interpretation and limitation

This is real-PostGIS, fixture-mode HTTP evidence for `AT-AUTH-02` and closes the documented functional `DEV-02` access-acceptance gap. It proves neither browser behaviour nor production Identity/database compatibility; it does not cover registration, password recovery, lockout, migrations, live-provider access, deployment, or branch-protection enforcement. Because the existing boundary passed when the acceptance test was added, this entry is not a red-to-green implementation story; it is a truthful late acceptance-coverage completion record.

### Impact and next action

`DEV-02` is now recorded as **Done (functional slice)**. The implementation revision passed the feature-to-`develop` quality gates; this factual-evidence follow-up must pass the same rerun before merge. The project owner remains the only person who decides when `develop` is released to `main`.

## LOG-2026-11-11-18 — Durable worker heartbeat and safe readiness boundary proven

**Phase/task:** Phase 2 `DEV-08C`, `AT-OPS-03` application/dependency health boundary (third part of `DEV-08`)\
**Specification trace:** `US-09` AC3; `FR-16`; `QR-01`, `QR-02`, `QR-06`, `QR-10`\
**Thesis theme:** TDD, observable worker lifecycle, safe operational status, and integration quality\
**Environment:** Local Git feature branch `feature/health-readiness-heartbeat`; .NET SDK `10.0.402`; separate .NET Worker executable; ASP.NET Core health checks/Razor Pages test host; EF Core/Npgsql/PostGIS; explicit loopback-only disposable PostGIS profile; local Release CI-shaped checks; hosted GitHub Actions and SonarQube Cloud PR `#20` evidence; no browser automation, live provider, deployment, Hetzner action, public endpoint, or production configuration

### Question or hypothesis

Can a separately hosted fixture worker write a durable heartbeat only after a successful database cycle, while public-safe Web liveness and readiness endpoints distinguish a running Web process from an unavailable database or missing/stale worker?

### Method or change

The first focused tests were deliberately compile-red: `CS0234`/`CS0246` confirmed that the health-check namespace, worker heartbeat store, worker-cycle seam, and health-check types did not exist. The initial health route assertion then failed because the safe response correctly reported `not_ready` for the intentionally unreachable database rather than the test's incorrect `healthy` expectation.

A separate `DarkVessels.Worker` executable now validates the existing fixture-only source policy and hosts `FixtureInvestigationWorker` as a sequential `BackgroundService`. Its first cycle runs immediately, then waits by the configured poll interval. `FixtureWorkerCycle` calls the existing processor once and writes a heartbeat only after it returns successfully; a processor failure reaches no heartbeat write. The persistence model stores one row keyed by configured worker name and a UTC successful-cycle timestamp, with no history, hostname, process ID, order, selection, payload, exception, credential, or configuration data.

The Web host registers two built-in health checks. `/health/live` filters out dependency checks and proves only that the Web pipeline can answer. `/health/ready` uses a bounded `CanConnectAsync` database probe plus a durable named-worker heartbeat check. A fresh heartbeat is healthy; a missing, stale, or future timestamp is degraded. Both degraded and unhealthy readiness states map to `503`. The response writer serialises only fixed `status`, `database`, and `worker` strings and excludes health-check descriptions, exceptions, data, connection strings, timestamps, and configuration.

### Evidence

- Focused default tests: `DatabaseReadinessHealthCheckTests` `1`, `WorkerHeartbeatHealthCheckTests` `4`, `HealthEndpointTests` `1`, `FixtureWorkerCycleTests` failure path `1`, and `FixtureInvestigationWorkerTests` `4` passed. They cover bounded fail-closed database/heartbeat probes, fresh/missing/stale/future heartbeat classification, separate anonymous liveness versus unavailable readiness, safe failure-body absence checks, no heartbeat after a controlled processor failure, immediate hosted-worker cycle invocation before its long polling wait, and fixed-warning/retry behaviour for known database, persistence, and processing failures.
- Real PostGIS checks: `FixtureWorkerCycleTests` persisted a known UTC heartbeat after a successful idle database cycle; `HealthEndpointPostGisTests` proved `200` for fresh database/heartbeat readiness and `503` for both missing and stale heartbeat while the database component remained healthy. The full tagged Release categories then passed: Infrastructure `26` and Web `17`, both with `0` failures/skips.
- The separately executable Worker host was briefly started against the disposable profile with only fixture-mode configuration. A direct read of the test-only `worker_heartbeats` table observed the expected worker name with a fresh UTC timestamp; it was stopped cleanly. This proves the local host composition, not a deployed process.
- Release formatting verification completed without changes; the full Release build with `--warnaserror` reported `0` warnings and `0` errors. `npm run test:client` passed.
- Final default offline Release suites before the focused gate repair: Domain `62` passed; Infrastructure `49` passed and `26` explicit PostGIS tests skipped; Web `74` passed and `17` explicit PostGIS tests skipped; all had `0` failures.
- Quality-gate follow-up: the first hosted PR `#20` scan passed Core CI and scanner upload but the published SonarCloud gate reported `79.2%` coverage on new code against the required `80%`. The threshold was retained. Focused tests now prove invalid worker/readiness-policy rejection, a cancelled heartbeat probe failing closed, cancellation-aware worker shutdown without a false failure warning, and an existing durable heartbeat being updated rather than duplicated. The focused default tests and the real-PostGIS durable-update test passed locally; Release formatting and the warnings-as-errors build remained clean. Repair revision `d7e6be5` then passed `Continuous Integration / Verify`, `SonarQube Cloud / Analyze`, the published `SonarCloud Code Analysis` quality gate, and CodeRabbit before PR `#20` merged to `develop` as `0204ea4`.

### Observed result

When the Web test host used its intentionally unusable data connection, `/health/live` returned `200` with `healthy`, while `/health/ready` returned `503` with `not_ready`, `database: unhealthy`, and `worker: unhealthy`; its body contained none of the host name, connection configuration key, or test user value. Against the real disposable database, a fresh worker heartbeat changed readiness to `200`; removing or ageing that same durable row changed only readiness back to `503` while liveness stayed independent.

### Interpretation and limitation

This is local fixture, hosted-worker seam, real-PostGIS, and Web test-host evidence for the application-versus-dependency portion of `AT-OPS-03`. It does not prove a Docker Compose or Hetzner web/worker deployment, migrations, restart recovery, external-provider availability, a live Copernicus probe, browser/operator dashboard, production monitoring sink, metrics/queue age/duration measurement, retry policy, atomic or multi-worker claiming, or a public endpoint. The one-worker heartbeat deliberately reports only successful completed cycles; its maximum age must be configured to tolerate the valid processing duration for the target environment.

### Impact and next action

`AT-OPS-03` now has local implementation evidence, but `DEV-08` remains **in progress** because the planned QR-10 measurements and later operational/deployment evidence have not been added. The focused coverage repair preserves the `80%` new-code gate rather than weakening it. The feature passed the feature-to-`develop` CI/SonarQube Cloud checks and is merged to `develop`; the project owner alone decides if and when `develop` is promoted to `main`.

## LOG-2026-11-11-20 — Post-merge quality evidence reconciled

**Phase/task:** Continuous evidence maintenance `THS-02`; early CI enforcement `CI-01`\
**Specification trace:** `QR-01`, `QR-02`, `QR-07`, `QR-12`, `QR-14`, `QR-16`\
**Thesis theme:** TDD delivery discipline, quality-gate evidence, and explicit operational limitations\
**Environment:** Local clean `develop` checkout; read-only Git/GitHub metadata inspection; GitHub Actions and SonarQube Cloud evidence for PRs `#20` and `#21`; no repository-setting mutation, live provider, credential, deployment, browser automation, public endpoint, or Hetzner action

### Question or hypothesis

After the worker/readiness and anonymous-access slices are merged, can the evidence record distinguish successful manual quality-gate delivery from platform-enforced branch protection, without overstating the current repository capability?

### Method or change

The final status of the two feature PRs was reconciled against their GitHub check records and merge commits. The current `develop` and `main` ancestry was inspected without changing either branch. A read-only GitHub branch-protection request was used to identify the remaining `CI-01` enforcement constraint; no rule, secret, workflow, visibility, or account setting was changed.

### Evidence

- PR `#20` repair revision `d7e6be5` passed `Continuous Integration / Verify`, `SonarQube Cloud / Analyze`, the published `SonarCloud Code Analysis` quality gate, and CodeRabbit before merging to `develop` as `0204ea4`.
- PR `#21` reconciliation revision `9dba9b8` passed the same Core CI, scanner, published quality-gate, and CodeRabbit checks before merging to `develop` as `5c63be5`.
- At inspection, `origin/develop` was an ancestor of `origin/main`; the independent release merge was `c87323d` (`Merge pull request #22 from mitanuriel/develop`). This records repository history only, not a deployment or live-service result.
- A read-only request for `develop` branch protection returned GitHub `403` with the platform message that this private repository requires GitHub Pro or a public repository to enable the feature. No branch-protection configuration was attempted or altered.

### Observed result

The established feature-to-`develop` routine produced two independently passing, merged PRs. The release branch contains their integration history, but the required-check policy remains manually enforced because branch protection is unavailable under the current repository plan.

### Interpretation and limitation

This is factual Git/GitHub quality-process evidence, not evidence of a deployment, an image, a live Copernicus request, browser execution, performance, or a platform-enforced merge block. Changing account tier or repository visibility is an owner decision with security and project implications; it must not be inferred from a green workflow.

### Impact and next action

`CI-01` remains **in progress** with a documented platform constraint, while its manual feature/PR verification routine remains mandatory. No further implementation slice is unblocked: `DEV-09` requires explicit owner approval for the live-provider scope, account, credential, and opt-in test gate; later browser, performance, deployment, and Sentinel-2 decisions remain blocked or parked.

## LOG-2026-11-12-01 — Offline live-provider contract and fail-closed policy proven

**Phase/task:** Phase 4 preparation, `DEV-09A`\
**Specification trace:** `US-04`; `FR-06`, `FR-07`, `FR-15`, `FR-21`; `QR-03`, `QR-04`\
**Thesis theme:** Test-driven delivery, external-service boundary design, safety limits, and evidence-led scope control\
**Environment:** Local feature branch `feature/live-provider-contract`; .NET SDK `10.0.402`; xUnit; fixture/default composition; local OpenCover report; no Copernicus account, credential, endpoint, HTTP request, live test, deployment, or hosted-PR result

### Question or hypothesis

Can the project prepare the live-data boundary without changing the reliable fixture demonstration, while proving that an unapproved, disabled, incomplete, or unbounded live configuration cannot construct or contact a provider?

### Method or change

The first `DEV-09` slice began with compile-red contract tests; `CS0234` and `CS0246` confirmed that the provider namespace and types did not yet exist. The implementation adds a provider-neutral asynchronous `IInvestigationDataProvider` contract, typed search/acquisition requests and outcomes, and a lazy `GuardedLiveDataProvider`. The policy enables construction only for canonical `live` mode, explicit enablement, and complete server-side credential presence; it carries no credential value. Any other state returns only the existing closed `authentication_or_configuration` diagnostic kind before the provider factory is called.

The bounded request shape holds a full WGS84 AOI, inclusive date range, exact `sentinel-1` collection, and approved effective limits. Its constructor rejects both absent/zero and excessive limits: at most five offers, 20 seconds for search, 90 seconds for acquisition, 1024 by 1024 pixels, and 2 MiB. Sentinel-2 remains outside this slice. The code has no HTTP client, endpoint, configuration binding, persistence wiring, UI wiring, fixture-composition change, or live test.

### Evidence

- Focused offline provider-contract tests: `36` passed, `0` failed, `0` skipped. They prove fail-closed no-construction paths, bounded Sentinel-1 forwarding, typed no-data/success/closed-failure outcomes, oversized/invalid-bound rejection, UTC provider-time validation, and the enabled factory-null failure boundary.
- The focused OpenCover report shows `100%` sequence and branch coverage for the instrumented concrete `Providers` contract classes.
- `dotnet format DarkVessels.sln --verify-no-changes --no-restore` completed without changes.
- Release build with `--warnaserror` completed with `0` warnings and `0` errors.
- Final default offline Release suites: Domain `62` passed; Infrastructure `90` passed and `27` explicit PostGIS tests skipped; Web `76` passed and `18` explicit PostGIS tests skipped; all had `0` failures. `npm run test:client` passed.
- No PostGIS rerun was needed for this slice because it changes neither persistence nor spatial implementation. Hosted CI will still run the full configured profile if and when this feature PR is opened.
- AI assisted with boundary design and test identification; the focused test/coverage run, formatter, Release build, default suites, and client test were independently executed locally.

### Observed result

Fixture, unknown, disabled, and incomplete-live policy values returned a closed safe failure without provider construction. Only the explicitly enabled in-memory test policy forwarded the exact bounded Sentinel-1 request to the injected fake. Values over the approved caps were rejected before any provider call. The implementation introduced no network route or credential-bearing value.

### Interpretation and limitation

This is local, offline contract evidence only. It does not prove that Copernicus accepts a request, that OAuth works, that an account or quota is available, that a preview is stored safely, that a result/provenance is persisted, or that the worker/UI/provider composition works with real data. The request contract assumes the AOI and date range have already passed the existing trusted selection validation; future live composition must preserve the 25 km²/31-day boundary or provide an equivalent guard before a real request. It is not a live-integration, deployment, browser, performance, or hosted-quality-gate claim. The focused coverage report does not replace the PR's independent project-wide coverage and SonarQube Cloud analysis.

### Impact and next action

`DEV-09` is now **in progress**, with `DEV-09A` safely complete pending the normal feature-to-`develop` PR evidence. Before the next slice introduces an account, acceptance of provider terms/quota, credentials, endpoint configuration, an HTTPS request, or an opt-in live integration check, the project owner must explicitly approve that external-service boundary and its named bounded request.

## LOG-2026-11-12-02 — CDSE account milestone and local credential boundary prepared

**Phase/task:** Phase 4 preparation, `DEV-09B`\
**Specification trace:** `US-04`; `FR-06`, `FR-07`, `FR-15`, `FR-21`; `QR-03`, `QR-04`\
**Thesis theme:** Test-driven configuration safety, secret handling, and controlled external-service preparation\
**Environment:** Local feature branch `feature/copernicus-config-boundary`; .NET SDK `10.0.402`; xUnit; owner-managed CDSE account reported verified with 2FA enabled; no OAuth client, client ID, client secret, access token, endpoint, HTTP request, live test, deployment, or hosted-PR result

### Question or hypothesis

Can local Web and Worker compositions recognise whether server-side Copernicus credentials are complete without retaining a value, changing fixture behaviour, or making an external request, after the project owner has prepared the account boundary?

### Method or change

The project owner reported that a Copernicus Data Space Ecosystem account was verified and two-factor authentication enabled. No account identifier, OAuth client, credential, or token entered the repository or this evidence record.

The first configuration test was deliberately compile-red: `CS0103` confirmed `CopernicusCredentialPresence` did not exist. It is a stateless helper that evaluates two configuration strings only long enough to return a boolean. Web and Worker composition roots pass that boolean to the existing fail-closed `LiveProviderPolicy`, register the resulting policy, and continue to call the existing fixture-only `SourcePolicySnapshot`. The Worker configuration was extracted to a testable `WorkerComposition` seam; its initial test was also compile-red with `CS0103` before that type existed. Both server projects now carry unique, non-secret `UserSecretsId` metadata for later local-development storage only.

### Evidence

- Focused local tests: `CopernicusCredentialPresenceTests` `8` passed; Web `LiveProviderConfigurationTests` `2` passed; Worker `WorkerCompositionTests` `2` passed. They prove absent/blank credentials are incomplete, fixture mode remains live-disabled even with credential-like values, and an attempted live source policy still fails before a provider could be constructed.
- Focused OpenCover evidence: `CopernicusCredentialPresence` reached `100%` sequence and branch coverage; `WorkerComposition` reached `100%` sequence coverage. No production host or worker cycle was started during these tests.
- Release formatter verification completed without changes. Release build with `--warnaserror` completed with `0` warnings and `0` errors.
- Final default offline Release suites: Domain `62` passed; Infrastructure `100` passed and `27` explicit PostGIS tests skipped; Web `78` passed and `18` explicit PostGIS tests skipped; all had `0` failures. `npm run test:client` passed.
- No PostGIS rerun was needed because this slice changes neither persistence nor spatial implementation. Default CI receives no Copernicus setting and remains offline.
- AI assisted with the configuration-boundary design and test identification; the red/green tests, coverage runs, formatter, build, default suites, and client test were independently executed locally.

### Observed result

Both local hosts can receive inert configuration values and expose only a disabled `LiveProviderPolicy` while fixture mode is active. The configured values are not represented by a public object or log entry. A `live` source policy still stops at the existing fixture-only policy; no provider factory, adapter, token request, or background worker execution is reachable.

### Interpretation and limitation

This is account-preparation and local configuration-boundary evidence, not authentication or provider evidence. A `UserSecretsId` is only a non-secret pointer to a local development store; no actual user secret has been set. The slice does not prove OAuth client creation, token exchange, CDSE availability/quota, HTTP error mapping, live catalogue search, preview acquisition/storage, worker/UI live composition, browser execution, deployment, or Hetzner operation. The existing 25 km²/31-day trusted-selection validation must remain in the later live composition before any real request.

### Impact and next action

`DEV-09B` is locally complete pending the normal feature-to-`develop` PR evidence. Once it is merged, the owner may create a short-lived, backend-only CDSE OAuth client and enter its values locally through the new User Secrets metadata without sharing them. A later adapter slice remains separate, and the first real request still needs explicit owner approval with a named bounded Sentinel-1 request.

## LOG-2026-11-12-03 — Offline provider terminal-outcome bridge proven

**Phase/task:** Phase 4 preparation, `DEV-09C`\
**Specification trace:** `US-04` AC3–AC5; `FR-04`; `FR-11` safe-classification portion; `FR-15`; `QR-03`, `QR-04`, `QR-08`\
**Thesis theme:** Test-driven external-boundary preparation, safe lifecycle mapping, and failure redaction\
**Environment:** Local feature branch `feature/provider-terminal-outcomes`; .NET SDK `10.0.402`; xUnit; controlled in-memory provider and fixed clock; no OAuth client, credential, HTTP client, endpoint, Copernicus request, live test, deployment, or hosted-PR result

### Question or hypothesis

Can typed provider terminal outcomes reach the existing investigation lifecycle without weakening fixture isolation, accepting raw diagnostics, or pretending that a live success is ready for preview persistence?

### Method or change

The first test was compile-red with `CS0246`, confirming that `ProviderTerminalOutcomeProcessor` did not exist. The new unregistered Infrastructure seam accepts an already-acquiring investigation plus a bounded provider acquisition request. It returns `false` before provider invocation for terminal investigations, rejects queued and non-`live` investigations before invocation, and forwards only active exact-`live` work to a controlled provider.

`ProviderAcquisitionNoData` maps to the existing `no_matching_renderable_result` safe code. `ProviderAcquisitionFailure` supplies only its closed `DiagnosticKind` to the existing `SafeOperationalDiagnosticRecorder`; no raw payload, configuration, credential, HTTP response, or exception text is accepted by the bridge. A `ProviderAcquisitionSucceeded` intentionally throws without changing the active investigation because the preview-storage, source-provenance, result-persistence, and presentation decisions have not yet been made.

### Evidence

- Focused red → green test run: the missing-type compile error was followed by `14` passing `ProviderTerminalOutcomeProcessorTests`, with `0` failures and `0` skips.
- The tests cover typed no-data; all six closed failure classifications and their existing allow-listed category/code pairs; sequential terminal re-delivery without a second provider call; queued and fixture-mode rejection before provider invocation; dependency validation; and refusal to persist a typed success.
- The bridge is absent from Web and Worker composition. It adds no HTTP client, endpoint, credential read, source-policy change, provider registration, or external test capability.

### Observed result

The offline processor applies no-data and normalised failure outcomes to an active live-mode domain object while preserving the existing terminal-state guard. Fixture jobs cannot route through it, and a future success cannot accidentally be stored using the fixture-only preview/result model.

### Interpretation and limitation

This is a controlled in-memory outcome-mapping proof, not a worker, persistence, concurrency, OAuth, HTTP, or live Copernicus proof. In particular, the processor must remain unregistered until a separate success path validates preview storage, provenance, and result presentation; if it were wired to a real provider today, a returned success would leave the job active and a later delivery could reacquire data. Concurrent delivery remains a later worker/persistence proof. CDSE dashboard access is currently denied despite account verification and 2FA, and the owner has submitted a support ticket; no OAuth value has been created or stored.

### Impact and next action

`DEV-09C` narrows the remaining live work without consuming the external service. Its feature PR [#27](https://github.com/mitanuriel/DarkVessels/pull/27) passed `Verify`, `Analyze`, and the SonarCloud quality gate, then merged to `develop` at `4e9b86e64dae42e1d36d11b40ceafcc8b5465c4d`. Continue to wait for CDSE support before creating an OAuth client or introducing endpoint/HTTP configuration. The next safe design decision is the success-only preview-storage and provenance boundary; the first actual provider call remains an owner-approved, named bounded Sentinel-1 check.

## LOG-2026-11-12-04 — Map-first web experience specified

**Phase/task:** UX refinement, `UX-01`\
**Specification trace:** `US-15`; `FR-25`, `FR-26`; `QR-17`; related `US-00`, `US-01`, `US-07`, `US-11`, `US-14`\
**Thesis theme:** User-centred interface design, accessibility-by-design, scope control, and testable acceptance criteria\
**Environment:** Documentation-only feature branch `feature/map-first-experience-spec`; repository source/requirements audit; no production layout, browser runtime, external map request, Copernicus call, secret, deployment, or hosted-PR result

### Question or hypothesis

How can the functional but visually raw Razor Pages prototype become a coherent, map-first maritime interface without weakening the existing fixture, security, ownership, and offline-test boundaries?

### Method or change

The current Web project was reviewed against the product flow and security constraints. The audit found no shared Razor layout, no site stylesheet or responsive shell, a minimal home page, fixed-size inline map containers, and only detail routes for orders/operations. The design response is [map-first web experience](../../specs/active/map-first-web-experience.md): the public home becomes a full-viewport world-map overview; a small upper-corner control opens compact navigation; and authorised workflow pages use a responsive side/bottom information panel above contextual map content.

The owner described the menu as initially invisible. The documented refinement makes it visually quiet but always discoverable: it remains a native, labelled, keyboard-focusable control with visible focus, `aria-expanded`, explicit close behaviour, and `Escape` support. The navigation matrix exposes only sign-in to visitors and scoped request/order entries to Buyers and Analysts once the separately planned ownership-filtered order index exists; it exposes no customer-record browser to Operators. A generic purchase/checkout link is explicitly disallowed because checkout still depends on a server-authorised selection and offer.

The requirements now add `US-15`, `FR-25`, `FR-26`, and `QR-17`; the acceptance catalogue adds `AT-UX-01` through `AT-UX-04`; and the traceability/task/technical-plan documents record implementation sequencing. Existing keyboard GeoJSON input, safe no-JavaScript text, fixture/simulated labelling, server-side access enforcement, and no-network test constraints are retained.

### Evidence

- Documentation review identified that the existing map scripts use public Leaflet/OpenStreetMap resources and fixed initial geometry/map sizes, while current Node tests use deterministic doubles rather than a browser or tile service.
- The new design document specifies the landing/map shell, visual hierarchy, route/page blueprints, role-aware navigation matrix, desktop/tablet/compact layout behaviour, accessibility/fallback policy, and testable future acceptance scenarios.
- The acceptance catalogue and traceability matrix now make the planned visual/navigation evidence explicit instead of implying that existing server/test-host map contracts prove a real browser experience.

### Observed result

The project has a concrete visual and interaction direction that can be built incrementally: a public global map frame, persistent simulated/fixture labelling, compact accessible navigation, and map-contextual workflow panels. The documented boundaries prevent the redesign from becoming a hidden live-data switch, an unauthorised data browser, or a replacement for the existing server-side policy checks.

### Interpretation and limitation

This is a planning/design result, not an implementation or usability claim. No `_Layout.cshtml`, stylesheet, menu script, authenticated order index, responsive rendering, browser execution, keyboard/screen-reader session, tile fallback, visual comparison, or deployment has been added or tested. Actual colours, contrast, motion, and final visual assets must be reviewed during `UX-02`; later fixture-browser evidence must test semantic labels, focus, and safe fallback behaviour rather than fragile pixels or public tile availability.

### Impact and next action

`UX-01` is complete as a specification task. `UX-02` and the separate ownership-filtered orders-index `UX-03` are planned implementation slices; the full responsive/browser/accessibility proof remains `DEV-10`. None of those outcomes can be claimed merely because the documentation is complete. CDSE dashboard support remains the separate blocker for actual OAuth/live-provider work.

## LOG-2026-11-12-05 — Map-first shared shell implemented with local contract evidence

**Phase/task:** UX refinement, `UX-02`\
**Specification trace:** `US-15`; `FR-25`, `FR-26`; `QR-01`, `QR-11`, `QR-17`; related access boundaries in `US-00`/`FR-18`/`FR-23`\
**Thesis theme:** Test-driven user-interface refinement, accessibility-by-design, and scope-safe presentation\
**Environment:** Local feature branch `feature/map-first-shell`; .NET SDK `10.0.402`; Razor Pages test host; Node client-script contracts; disposable local PostGIS profile; no Copernicus request, OAuth value, live provider, deployment, browser runtime, hosted PR, CI, or SonarCloud result

### Question or hypothesis

Can the specified full-page map-first direction be implemented as a shared Razor shell without leaking fixture/customer information, weakening server-side role boundaries, or making pointer/JavaScript map interaction the only way to understand or complete an available workflow?

### Method or change

The first tests were deliberately red: `MapFirstShellTests` had three failures because the Web project had no document shell, navigation, or home-map contract, and the new Node disclosure test could not load a missing `site-navigation.js`. The implementation then added a common `_Layout.cshtml`/`_ViewStart.cshtml`, global responsive stylesheet, skip link, persistent fixture-demonstration badge, compact native-button menu, and a local disclosure script. The menu exposes `aria-controls`/`aria-expanded`, opens without hover, exposes a close control after JavaScript loads, handles `Escape`, and restores focus to its trigger.

The public home route now has an illustrative full-viewport global Leaflet map at a global overview, a concise text explanation, a read-only named map region, and map/script-unavailable text. It contains no selection, organisation, order, result, operator, offer-catalogue, or fixture-record data. The map does not call Copernicus or a provider. Existing selection-review and result maps keep their conditional authorised rendering, IDs, text fallbacks, and scripts, but now place Leaflet resources in layout sections and receive responsive sizing from the shared stylesheet.

Rendered navigation is intentionally narrower than the future design matrix: Visitor receives Home and Sign in; Buyer and Maritime Analyst receive Home and New data request; Platform Operator receives Home. The project still has no sign-out/account route or ownership-filtered orders index, so this slice creates neither those links nor a generic checkout, order, or operator-customer browse entry. Existing server-side authorisation and direct-route behaviour are unchanged.

### Evidence

- Final focused Razor contract: `MapFirstShellTests` passed `4` of `4` tests. It proves the safe public shell, no-JavaScript navigation markup, fixture badge, named home map/fallback, Buyer/Analyst request entry, and Operator omission of customer workflow links.
- `npm run test:client` passed. The Node contracts exercise disclosure open/close state, `Escape`, focus restoration, absent-DOM safety, and home-map no-library/tile-error fallbacks. An isolated equivalent `c8` run reached `100%` statement, branch, function, and line coverage for both `home-map.js` and `site-navigation.js`; it used a temporary reports directory because pre-existing ignored local V8 artifacts were not writable in this sandbox.
- Release formatter verification completed without changes; Release build with `--warnaserror` completed with `0` warnings and `0` errors.
- The final default offline Release suites passed: Domain `62` passed; Infrastructure `114` passed with `27` explicit PostGIS tests skipped; Web `82` passed with `18` explicit PostGIS tests skipped; all had `0` failures. The disposable profile then passed the real persistence groups: Infrastructure `27` passed and Web `18` passed; the local container and volume were removed afterwards.
- AI assisted with the UI implementation and scoped review. Red/green tests, formatter, build, Node contract, and fixture/PostGIS test commands were executed locally; no hosted-quality result is substituted for them.

### Observed result

The previously raw prototype now has a consistent dark maritime shell: a full-page public world-map presentation, restrained upper-corner menu, visible fixture status, responsive panels/maps, and clearer safe form/error states. The page structure gives all regular Razor pages one semantic header/main shell while keeping binary preview responses outside the view pipeline. The new code changes presentation and client contracts only; it does not change persisted data, provider policy, access calculations, or lifecycle semantics.

### Interpretation and limitation

This is local semantic/contract evidence, not a completed usability or visual-accessibility evaluation. It does not prove actual browser viewport behaviour, real keyboard traversal or screen-reader output, colour contrast, animation/reduced-motion presentation, OpenStreetMap/Leaflet CDN availability, browser tile fallback, mobile layout, hosted CI/SonarCloud checks, deployment, or the full `AT-UX-01`–`AT-UX-04` suite. The map page uses existing external Leaflet/OpenStreetMap presentation resources, but its Node tests use local doubles and do not depend on a public tile service. The future no-JavaScript navigation is available through `<noscript>`; a stronger runtime-JavaScript-failure fallback remains a possible refinement rather than a claimed proof.

### Impact and next action

`UX-02` is locally complete as an implementation slice and ready for the normal feature PR to `develop`; its hosted Verify/Analyze/Sonar evidence must be recorded only after that PR runs. `UX-03` remains the next separate UI data slice: add an ownership-filtered Buyer/Analyst orders index before exposing any order-navigation link. `DEV-10` remains responsible for controlled browser, viewport, accessibility, and end-to-end fixture evidence. CDSE support/access remains a separate blocker for actual live-provider work.

## LOG-2026-11-12-06 — Fixture-demo registration reaches the protected map safely

**Phase/task:** Fixture identity onboarding, `DEV-02B`\
**Specification trace:** `US-16`; `FR-27`; `QR-01`, `QR-03`, `QR-12`, `QR-14`; `AT-REG-01..02`\
**Thesis theme:** Test-driven onboarding boundary, access control, and scope-safe demonstration design\
**Environment:** Local feature branch `feature/demo-account-registration`; .NET SDK `10.0.402`; Razor Pages `WebApplicationFactory` with in-memory SQLite Identity; Node client-contract checks; disposable local PostGIS regression profile; no production Identity database, browser runtime, hosted PR/CI/Sonar result, deployment, Copernicus credential, OAuth client, or live-provider request

### Question or hypothesis

Can an unauthenticated visitor enter the existing protected selection map through a deliberately narrow demo-account route without adding a production-registration capability, allowing a client to choose a role or organisation, or weakening the existing identity and ownership boundaries?

### Method or change

The owner approved a fixture-only exception to the historical registration exclusion. `DemoRegistrationPolicy` is disabled by default and permits the route only when explicit demo registration, seeded fixture identity, and fixture source mode are all present; a contradictory enabled configuration fails at startup. The `Register` Razor Page otherwise returns safe `404` responses for disabled or already-authenticated requests.

The form accepts only display name, user ID, password, and password confirmation. Its service creates a new Identity user inside a scoped transaction, derives a fresh server-generated `demo-org-*` organisation identifier, and grants exactly `Buyer`. No browser-supplied role or organisation value is bound or used. The page clears password values from both the bound input and `ModelState`, signs in only after the service succeeds, and redirects only to the existing `/selections/new` route.

The initial registration route tests were red before that route and service existed. A subsequent review added regression checks for before/after identity count, tampered extra role/organisation form keys, malformed user ID, absent antiforgery token, missing Buyer role, disabled policy at both page and service boundaries, duplicate user ID, password mismatch, and already-authenticated use. The role-unavailable test exposed an `Identity` exception path during implementation; the service now pre-checks the Buyer role and treats an unexpected missing-role race as a safe failure with transaction rollback.

### Evidence

- Focused registration and policy suite: `14` passed, `0` failed, `0` skipped. It proves the valid redirect/session/map entry, exactly-one identity increment, Buyer-only/generated-organisation assignment, tampered-field isolation, password non-echo on validation errors, duplicate/malformed/disabled/authenticated no-create paths, antiforgery rejection, and the service-level policy guard.
- `npm run test:client` passed. Release formatter verification required no change, and the Release build with `--warnaserror` passed with `0` warnings and `0` errors.
- Full default Release regression: Domain `62` passed; Infrastructure `114` passed with `27` explicitly tagged PostGIS tests skipped; Web `96` passed with `18` explicitly tagged PostGIS tests skipped; all had `0` failures.
- The disposable local PostGIS profile then passed Infrastructure `27` and Web `18` tests, both with `0` failures and `0` skips. Its container, network, and test-only volume were removed afterwards.
- AI assisted with implementation and review. The scoped red/green and regression evidence is local; no hosted status is substituted for it.

### Observed result

An enabled fixture demonstration can now create an isolated Buyer account and arrive authenticated at the existing AOI selection map. The route cannot grant an Analyst or Platform Operator role, join an existing fixture organisation, retain submitted password values in an error response, or create an account when its policy, antiforgery, validation, Buyer-role, or session preconditions fail.

### Interpretation and limitation

This is a local test-host account-onboarding proof, not production registration. It does not prove a real browser interaction, accessibility/viewport behaviour, PostgreSQL Identity compatibility or migrations, email confirmation, password recovery, lockout, rate limiting, invitations, account administration, external identity, deployed configuration, hosted CI/Sonar, or a live Copernicus workflow. The public home map remains read-only; authenticated data selection retains its existing server-side validation and access controls. The public service contract currently relies on its Razor Page for full input-shape validation; a future non-HTTP caller should internalise that contract or add equivalent validation before reuse.

### Impact and next action

`DEV-02B` passed its normal feature PR #31 checks: `Verify` passed in `2m16s`, SonarQube Cloud `Analyze` passed in `2m45s`, and the published SonarCloud quality gate passed in `29s`. It then merged to `develop` at `327d203d514981a5ee716d50a2041b966ff39bae`; `main` was not changed. The next safe product slice is the ownership-filtered Buyer/Analyst order index (`UX-03`) or the separately blocked live-provider work once CDSE access is resolved; neither is widened by this registration exception.

## LOG-2026-11-12-07 — Scoped order index completes the next map-first navigation slice

**Phase/task:** Map-first navigation refinement, `UX-03`\
**Specification trace:** `US-00` AC3–5; `US-15` AC4; `FR-18`, `FR-25`; `QR-12`, `QR-14`, `QR-17`; `AT-ORD-01`\
**Thesis theme:** Test-driven authorization, least-privilege UI design, and safe map-first workflow continuation\
**Environment:** Local feature branch `feature/ownership-filtered-orders-index`; .NET SDK `10.0.402`; Razor Pages `WebApplicationFactory` with fixture Identity; disposable local PostGIS profile; no browser runtime, hosted PR/CI/Sonar result, production Identity database, deployment, Copernicus credential, OAuth client, or live-provider request

### Question or hypothesis

Can the map-first menu expose a useful order-resumption route for Buyer and Maritime Analyst without turning it into an unfiltered customer browser or leaking ownership, organisation, checkout, result, preview, or diagnostic data?

### Method or change

The slice began red: the new order-index test could not compile because no list-summary contract existed, and the existing shell still asserted that neither Buyer nor Analyst had an `/orders` navigation entry. The implementation extends the existing `IPurchaseOrderReadService` rather than inventing a page-level query. Its `ListVisibleAsync` applies the same canonical requester rule as order detail: Buyer requires both matching user and organisation; Maritime Analyst requires matching organisation; every other role returns an empty list.

The list query projects before materialisation into a narrow `VisiblePurchaseOrderSummary`: order identifier/link, collection, fixture source mode, fulfilment state, and acquisition timestamp. It does not return owner, organisation, selection ID, checkout confirmation, correlation ID, quote, source identifier, result, preview, fixture outcome, or diagnostic fields. A new Buyer/Analyst-only `/orders` Razor Page receives the requester from the existing claims factory, presents the role-appropriate “My orders” or “Organisation orders” heading, and offers only detail links. It retains a neutral empty state. The shared menu now exposes the matching link only to Buyer or Analyst; Visitor and Platform Operator remain excluded.

### Evidence

- The initial expected-red focused run reported `CS0246` because `VisiblePurchaseOrderSummary` did not exist. After the minimum boundary/page implementation, the focused Web/navigation set passed `9` tests with `0` failures and `0` skips.
- The focused disposable-PostGIS service assertion passed `1` test and proves Buyer-own, Analyst-same-organisation, and Operator-empty list outcomes with deterministic order ordering.
- Formatter verification required no change; the warning-as-error Release build passed with `0` warnings and `0` errors; `npm run test:client` passed.
- Final default Release regression: Domain `62` passed; Infrastructure `114` passed with `28` explicitly tagged PostGIS tests skipped; Web `101` passed with `18` explicitly tagged PostGIS tests skipped; all had `0` failures.
- Final disposable PostGIS regression: Infrastructure `28` passed and Web `18` passed, both with `0` failures and `0` skips. The local test container, network, and test-only volume were removed afterwards.
- AI assisted with implementation and scoped review. The review found no P0/P1 authorization, projection, route, Razor-output, or navigation blocker; hosted-quality evidence remains future PR evidence.

### Observed result

Buyer now sees “My orders” and only their own safe order summaries. Maritime Analyst sees “Organisation orders” and only same-organisation safe summaries. Anonymous users are challenged and Platform Operator is redirected to access denied before the list boundary executes. The page provides no generic checkout, search/filter, pagination, bulk action, sign-out/account feature, result preview, or Operator customer-record capability.

### Interpretation and limitation

This is local Web-contract and PostGIS query evidence, not browser or deployment proof. It does not prove visual mobile/desktop behavior, keyboard/screen-reader execution, concurrency/pagination performance, PostgreSQL Identity behavior, full end-to-end account-to-order browser flow, hosted CI/Sonar results, or data from a live Copernicus provider. The index intentionally does not show an ownership label, organisation label, selection geometry, confirmation, correlation, quote, source identifier, result, preview, or diagnostic detail; authorised order detail retains its existing separate access rule.

### Impact and next action

`UX-03` is locally complete and ready for its normal feature-to-`develop` PR. It completes the implemented role-safe order-navigation link promised by the map-first design, while `DEV-10` still owns controlled browser, viewport, accessibility, end-to-end, and performance evidence. Live-provider work remains separately blocked on CDSE dashboard access and explicit owner approval.

## LOG-2026-11-12-08 — Full-map selection composition and safe hierarchy return

**Phase/task:** Map-first interaction refinement, `UX-04`\
**Specification trace:** `US-01` AC1–2; `US-11` AC3; `US-15` AC6–8; `FR-02`, `FR-03`, `FR-25`, `FR-26`; `QR-17`; `AT-UX-03..05`, `AT-CHK-02`\
**Thesis theme:** Test-driven interface refinement, accessible progressive enhancement, and safe workflow continuity\
**Environment:** Local feature branch `feature/selection-request-drawer`; .NET SDK `10.0.402`; Razor Pages `WebApplicationFactory`, Node client-script doubles and local `c8` report, and a disposable local PostGIS profile. No production account, Copernicus request, OAuth value, live provider, hosted PR/CI/Sonar result, deployment, or automated browser test is claimed.

### Question or hypothesis

Can an authenticated data request become a genuinely map-led interaction—rather than a conventional form card—while retaining a usable labelled non-pointer alternative, explicit server-authorised review/checkout, and predictable hierarchy navigation after a simulated purchase?

### Method or change

The first map-contract implementation was test-led: it initially lacked the selection shell, candidate action card, checkout-to-index redirect, and shared hierarchy resolver. Later focused red tests exposed the map-scale configuration and explicit request-review controls before implementation. Owner visual feedback then confirmed two interaction refinements: the user must not zoom farther out from the selected North Atlantic/European operating scale and must explicitly review their AOI with dates/collections before the existing server request begins.

The authorised `/selections/new` route now uses a full dynamic-viewport, bounded non-wrapping map with the owner-selected North Atlantic/European operating scale as its minimum zoom. It has a compact bottom date/collection rail, an enhanced-only `Load a demo request` control for the known versioned fixture AOI/date/collection set, hidden-until-valid contextual `Find simulated offers`/`Remove area` actions, and no prominent identity summary, undo button, clear block, or exposed raw GeoJSON. Loading the fixture example is deliberately only an input prefill: it neither submits nor creates a selection, offer, order, or checkout session. After the AOI, dates, and at least one collection are ready, the action opens a non-modal summary over the retained map. It displays the selected date values and collections, explains that it saves the selection only, and requires an explicit `Find simulated offers` submit before offer review. It closes when the geometry, dates, or collections change so a stale selection cannot be submitted. A chosen offer then has a distinct `Simulate purchase` route, and only the final `Create simulated order` action persists an order and returns to `/orders`. In an enhanced session the alternative action is converted to the same summary step and ordinary form submission is prevented until that action is enabled; the labelled `Alternative area input` retains its own ordinary submit only when JavaScript, Leaflet, or pointer input is unavailable. Client enhancement never purchases, opens checkout, navigates, or moves focus automatically.

A shared route-aware Back link now resolves only fixed internal parents, never browser history or a caller-supplied return URL. The confirmed simulated checkout redirect lands on the existing ownership-filtered `/orders` index, where the user can resume from a safe order summary rather than re-enter checkout.

### Evidence

- The final Node client contract passed. It covers the configured North Atlantic/European initial map position, minimum zoom, non-wrapping tile policy, known-fixture input prefill without automatic submission, candidate completion, contextual-card visibility/positioning, request-control readiness, selected date/collection summary, explicit offer-finding/change state, closure of a summary after either geometry or input changes, removal, valid keyboard GeoJSON, missing-Leaflet fallback, absent-DOM resilience, and absence of automatic submit/navigation/checkout code. `npm run test:client:coverage` also completed and normalised the local `c8` report.
- The focused Razor selection contract passed after the expected-red map/fallback and confirmation assertions. It proves the full-map shell, map instructions/status, compact native request controls, no rendered identity block, initially hidden contextual actions, non-modal selected-value confirmation with only its final submit, explicit labelled GeoJSON disclosure, and an ordinary alternative confirmation submit.
- Final default Release regression passed with zero failures: Domain `62` passed; Infrastructure `114` passed with `28` explicitly tagged PostGIS tests skipped; Web `115` passed with `18` explicitly tagged PostGIS tests skipped. The changed Web/persistence journey then passed its disposable-PostGIS group: `18` passed, `0` failed, `0` skipped.
- Release formatting verification completed without changes. The warning-as-error Release build completed with `0` warnings and `0` errors.
- AI assisted with the scoped implementation and review. The red/green contracts, regression suite, formatter, build, client coverage run, and Web PostGIS test were executed locally; no hosted status or browser visual result is substituted for that evidence.

### Observed result

The authenticated selection route now opens as a North Atlantic/European, full-page map workspace that cannot zoom farther out or repeat the world. A demonstrator can load the versioned fixture request into ordinary unsaved controls, or draw a valid candidate; after dates and collections are chosen, the user sees exactly what will be saved before simulated offers are shown. The selection request remains an ordinary server-validated submission. The user then chooses an offer, reaches a distinct simulated-purchase screen, and creates an order only through its final action; that action ends at the protected My orders/Organisation orders index. Every non-home page can offer a deterministic safe parent link.

### Interpretation and limitation

This is local markup/client-contract, server-route, and PostGIS evidence—not completed browser usability evidence. It does not prove actual desktop/mobile layout, visual hierarchy, pointer/touch behaviour, native date-picker variation, keyboard traversal, screen-reader speech, contrast, map tile/CDN availability, browser-history behaviour, hosted CI/Sonar, deployment, or live-provider capability. The local browser session is deliberately handed to the project owner for visual review before the ordinary feature PR is opened.

### Impact and next action

`UX-04` is locally complete and ready for owner visual feedback in the fixture-only local site. If the bounded operating-scale map, compact request rail, selected-value confirmation, alternative input, Back link, and review-to-orders flow are accepted, the next action is the normal feature-branch commit/PR to `develop`, where hosted checks can provide separate evidence. `DEV-10` retains browser, viewport, accessibility, end-to-end, and performance work; CDSE/live-provider work remains independently blocked.

## LOG-2026-11-12-09 — Direct fixture purchase refinement

**Phase/task:** Map-first interaction refinement, `UX-04`\
**Specification trace:** `US-01` AC1–2; `US-11` AC1–5; `US-12` AC3–4; `US-15` AC6–8; `FR-02`, `FR-03`, `FR-20`, `FR-22`, `FR-25`, `FR-26`; `QR-01`, `QR-03`, `QR-12`, `QR-17`; `AT-UX-05`, `AT-OFFER-03`, `AT-CHK-01..03`\
**Thesis theme:** Fixture-first UX refinement, route safety, and testable progressive enhancement\
**Environment:** Local feature branch `feature/selection-request-drawer`; .NET SDK `10.0.402`; Razor Pages `WebApplicationFactory`; Node client-script doubles and local `c8` report. No Copernicus credential, live-provider call, deployment, hosted CI/Sonar result, reset-heavy PostGIS run, or automated browser test is claimed.

### Question or hypothesis

Can the map request flow use plain purchase language and take the known one-offer fixture directly to a dedicated Purchase data page, while retaining clear validation guidance, a review/fallback path, exactly-once order confirmation, and fixture-only boundaries?

### Method or change

Replaced customer-facing request/purchase wording with `Purchase data`, `Review purchase details`, `Continue to purchase`, and `Confirm purchase`. The map loader now fills the exact `selection-valid-s1` square, `2024-09-09` through `2024-10-09`, and only `sentinel-1`.

After durable selection creation, the server reconstructs only the trusted validated semantic inputs and current fixture source mode for catalogue discovery. It redirects exactly one trusted option to `/selections/{id}/purchase`; multiple or zero options retain the `Available data` page. The purchase route is still independently authorised and revalidates the persisted visible selection/option before it creates an envelope or confirms an order. Its Back target is fixed to New data request, avoiding a direct-purchase/review redirect loop.

Once an AOI exists, the contextual map Purchase data action is enabled. If dates or a collection are absent, client enhancement names the omissions in the visible request status, applies a visual missing-state treatment, and focuses the first missing control. The bottom rail remains disabled until all request details are present. The Purchase data page now contains the only customer-facing payment notice: `This is a fixture demonstration. No real payment is taken. Confirming creates a demonstration order.`

### Evidence

- Warning-as-error Release build: `dotnet build DarkVessels.sln --configuration Release --no-restore --warnaserror` completed with `0` warnings and `0` errors.
- Focused Web selection/purchase/order contract run: `35` passed, `0` failed, `11` explicitly tagged PostGIS tests skipped because no explicit disposable test profile was started. It covers the exact single-fixture `/purchase` redirect, Available data/no-data rendering, purchase-page confirmation and `/orders` redirect, scoped orders, and the safe Back target.
- `npm run test:client:coverage` passed and normalised the local client LCOV report. The selection-map contract covers exact fixture prefill, contextual action enablement after an AOI, visible missing-field guidance/focus, review state, and no automatic navigation or checkout call.
- `git diff --check` passed after the refinement and documentation updates.
- A pre-existing local listener was serving the previous build. It was stopped for restart, but the current shell lacks `ConnectionStrings:Identity`; the app correctly failed fast rather than accepting invented configuration. No credential or connection-string value was read, created, or changed, and no browser visual result is claimed.
- One isolated fixture-demo account was created on the pre-existing local demonstration database before the stale build was identified. Its temporary session/cookie files were removed; no selection, order, or purchase confirmation was created through that account.
- AI assisted implementation, documentation, and local checks. The build, focused test run, and client coverage command were independently executed; no hosted or browser result is substituted for them.

### Observed result

The fixture-demo request now uses one known Sentinel-1 fixture option and its server path is deterministic: valid creation followed by one discovered option redirects to dedicated Purchase data, whose final confirmation retains the existing order-and-queued-investigation boundary and sends the user to My orders. Multi-option/no-data cases remain reviewable rather than being forced through a direct route. The contextual map action no longer appears broken once an AOI exists, while the persistent rail continues to communicate that incomplete request details cannot yet proceed.

### Interpretation and limitation

This is Web/client-contract and server-route evidence only. It does not prove a visual desktop/mobile layout, actual native date-picker behaviour, pointer/touch flow, screen-reader output, contrast, map/CDN availability, browser-history behaviour, or a live local end-to-end run. The local visual test remains pending until the owner provides/starts the existing safe local configuration; no live Copernicus action, credential, secret, server provisioning, or deployment is authorised by this refinement.

### Impact and next action

The refinement passes its implemented local checks and is ready for the normal non-`main` branch/PR workflow. Start the previously configured local fixture application and visually exercise `Map → Load a demo request → Purchase data → Review purchase details → Continue to purchase → Confirm purchase → My orders`; then record that browser observation separately. Keep `DEV-10` responsible for formal browser/accessibility evidence and keep `DEV-09` blocked pending confirmed CDSE access and explicit owner authorisation.

## LOG-2026-11-12-10 — Valid-month demonstration purchase and date-policy alignment

**Phase/task:** Map-first interaction refinement, `UX-04` / `DEV-04` / `DEV-05`\
**Specification trace:** `US-01` AC2; `US-11` AC1–5; `US-12` AC3–4; `US-15` AC8; `FR-02`, `FR-03`, `FR-20`, `FR-22`, `FR-26`; `AT-UX-05`, `AT-OFFER-01`, `AT-OFFER-03`, `AT-CHK-01..03`\
**Thesis theme:** Client/server policy alignment, deterministic fixture simulation, and secure route continuity\
**Environment:** Local `feature/selection-request-drawer`; .NET SDK `10.0.402`; Node client doubles; Razor `WebApplicationFactory`; isolated `darkvessels_test` PostGIS on `127.0.0.1:54329`; fixture-only Web site on `127.0.0.1:5055` with temporary SQLite Identity. No Copernicus request, credential, live-provider client, hosted CI/Sonar result, deployment, or infrastructure setup is claimed.

### Question or hypothesis

Can a user-selected valid 2026 month reach a separate Purchase data page and create a demonstration order, while an invalid longer range is stopped visibly before the apparently actionable Continue step?

### Method or change

The reported screenshot used `2026-06-23` through `2026-10-27`, which is 127 inclusive days against the configured 31-day policy. The server already rejected it, but client readiness checked only whether both date fields were non-empty. The review card could therefore reopen after the rejected response and make Continue appear inert.

The map now reads the configured maximum from server-rendered markup, displays `Maximum 31 days, including both dates`, parses real ISO calendar dates in UTC day units, and rejects malformed, reversed, or 32-plus-day input before review. The contextual map action remains available once an AOI exists, while the bottom rail and final review submit remain disabled. The first responsible control receives warning treatment and focus, server-returned AOI errors keep the alternative input expanded, and stale rendered validation text is cleared only when its input changes.

The exact embedded v1 fixture catalogue remains unchanged and authoritative. A new fixture-only discovery wrapper preserves any exact result first—including the explicit zero-offer case—and otherwise validates the persisted fixture selection before deriving one deterministic option per requested collection. Generated offer/source IDs are selection-bound; acquisition time lies within the requested dates; spatial context comes from the trusted AOI envelope; quote metadata is server-controlled; and `outcome-no-data` prevents an arbitrary AOI from inheriting the fixed Denmark success preview/markers. One collection therefore goes directly to `/purchase`; two options retain Available data. Checkout still reauthorises the persisted selection, rediscovers the same offer, protects the confirmation, persists the existing order/investigation aggregate, and redirects to `/orders`.

### Evidence

- Warning-as-error Release build passed with `0` warnings and `0` errors.
- Deterministic demonstration discovery tests: `5` passed, proving stable selection-bound metadata, one option per collection, preserved exact no-offer behaviour, and no fallback for live or over-limit selections.
- Focused non-resetting Web selection/purchase/orders contracts: `23` passed. The form contract includes the rendered 31-day policy, a 32-day no-create response, exact-fixture direct routing, and a valid unmatched 2026 one-collection direct route.
- `npm run test:client:coverage` passed. The client contract covers 31-day acceptance, the reported 127-day state, reversed/nonexistent dates, warning/focus state, blocked submit, correction and stale-error clearing, retained server AOI errors, and no automatic navigation.
- While the application was stopped, the isolated PostGIS generated-option confirmation test passed `1/1`; the focused Web selection/checkout PostGIS group passed `7/7`. No reset-heavy database test was run while the site was serving.
- A local authenticated HTTP journey submitted a valid unmatched Sentinel-1 request for `2026-09-27` through `2026-10-27`, received `/selections/{id}/purchase?offerId=offer-fixture-demonstration-{id}-s1`, verified the fixture/no-payment notice and `Confirm purchase`, posted the protected envelope, received `/orders`, and found the Sentinel-1 entry under `My orders`.
- A real headless Chrome run signed in, loaded the exact demo request, opened Review purchase details, continued to the distinct Purchase data URL, confirmed, and landed on My orders with a new queued Sentinel-1 order. Four screenshots show the loaded request, review card, separate confirmation page, and order index; the purchase page carried the required notice and action. The final Release build is serving on `http://127.0.0.1:5055` and was also opened in the owner's browser. Formal multi-viewport, keyboard, and assistive-technology evidence remains `DEV-10`.

### Observed result

The invalid screenshot range no longer opens an actionable review and now tells the user to choose 31 days or fewer. A valid 31-inclusive-day 2026 Sentinel-1 request no longer ends at a no-offer dead end: it enters the separate Purchase data page, whose only final action creates the demonstration order and lands on My orders. The browser run separately confirmed the exact demo journey and visual separation of review, purchase, and order-index states. Exact multi-option and explicit no-offer fixtures still exercise Available data.

### Interpretation and limitation

The generated option is deliberately a fixture demonstration, not evidence that satellite data exists for an arbitrary AOI/date, and it uses the safe `no_data` fulfilment outcome. This is local component, HTTP, PostGIS, client-contract, and owner-opened-site evidence; it is not a completed accessibility study, production-browser matrix, deployed environment, live-provider integration, or payment capability.

### Impact and next action

The reported route blocker is resolved within the fixture-first scope. Keep the local site available for owner review, preserve the exact demo loader as the most predictable success-preview fixture, and leave CDSE credential/server work blocked until access is restored and the owner explicitly authorises that milestone.

## LOG-2026-11-13-01 — Bounded CDSE OAuth and Sentinel-1 catalogue check proven

**Phase/task:** Phase 4 controlled live-provider implementation, `DEV-09D`\
**Specification trace:** `US-04` AC1, AC4–AC5; `FR-06`, `FR-07`, `FR-15`; `QR-03`, `QR-04`, `QR-06`, `QR-08`; `AT-OFFER-04`, partial `AT-LIVE-01`, `AT-LIVE-04`, `AT-CFG-01`\
**Thesis theme:** Test-driven external integration, bounded HTTP design, secret isolation, and evidence-led claim control\
**Environment:** Local `feature/copernicus-live-adapter`; .NET SDK `10.0.402`; xUnit; controlled `HttpMessageHandler`; one explicitly authorised `Category=LiveCopernicus` run; CDSE dashboard access resolved and owner-created backend OAuth client stored only in local Worker User Secrets; no credential value recorded; no preview, Process API, order wiring, deployment, or hosted-PR result

### Question or hypothesis

Can the project implement the real CDSE authentication and Sentinel-1 catalogue protocol behind its existing provider contract while retaining fixture-default composition, bounding every request/response, and preventing credential, token, or raw-provider detail from escaping?

### Method or change

The owner confirmed that CDSE dashboard access now works and that a backend OAuth client has been created. Its identifier and secret were injected only into the local Worker User Secrets store and do not appear in source, test data, command output, or this evidence record.

The new unregistered `CopernicusDataProvider` uses only the fixed CDSE identity token endpoint and fixed Sentinel Hub catalogue endpoint. It posts the client-credentials grant, validates the bearer token against a narrow token grammar, caches it before its refresh window, invalidates the matching cached value after a catalogue `401`/`403`, and classifies token-endpoint `400` as authentication/configuration. It posts a catalogue search containing no more than 512 trusted WGS84 polygon positions, the fractional-second-inclusive UTC date interval, `sentinel-1-grd` collection, selected maximum-offer limit, and a narrow field projection. Token responses are capped at 16 KiB, catalogue requests at 64 KiB, and catalogue responses at 1 MiB.

Returned JSON must identify the root as `FeatureCollection`, each item as `Feature` in the requested `sentinel-1-grd` collection, and each source identifier must be unique, length-bounded, and contain only the approved characters. Both valid STAC four-value 2D and six-value 3D bounding boxes are accepted, but their horizontal extent must be geographic, ordered, and overlap the requested AOI. The acquisition time must be UTC and inside the inclusive range. The application offer ID is a deterministic hash rather than a provider URL or raw browser value.

HTTP and parsing outcomes map only to the existing closed diagnostic kinds. Raw error bodies are discarded. Caller cancellation is propagated, while the adapter's own bounded timeout becomes the closed timeout outcome. `AcquireAsync` deliberately returns `authentication_or_configuration` without network contact because Process API rendering, preview storage, provenance persistence, and safe result presentation remain a separate boundary.

The explicit `LiveCopernicusFact` requires `RUN_LIVE_COPERNICUS_TESTS=true`; its test then separately requires canonical live mode, explicit enablement, and complete credentials from the Worker User Secrets store or environment. Its named request is limited to one Sentinel-1 offer, the 9 September through the fractional-second-inclusive end of 9 October 2024, a small fixed polygon, and the previously approved time/size caps. Its `HttpClient` disables automatic redirects.

### Evidence

- Focused offline provider verification passed `36` cases with `0` failures. It covers the exact token form, bearer catalogue request, AOI/date/collection/field/limit payload, fractional end time, 512-position cap, token reuse/refresh/`401` invalidation, token/source-ID characters, token-endpoint `400`, root/item/collection identity, AOI overlap, 4-/6-value bounding boxes, sanitised offer mapping, empty results, all closed HTTP classifications, malformed and oversized responses, timeout, caller cancellation, and the no-network acquisition guard. The implementation also guards the serialised request at 64 KiB, but that guard is not directly reachable after the stricter AOI-position limit.
- The tests use only inert `TEST_*` credential/token sentinels. Serialised outcomes are asserted not to contain the client identifier, secret, or access token.
- The separately authorised `Category=LiveCopernicus` command passed `1` test with `0` failures. CDSE accepted the OAuth exchange and returned exactly one sanitised Sentinel-1 offer for the fixed AOI/date request. The check reported `823 ms`; the complete test command took `1.3023 s`.
- Live output contained only the sanitised count and duration. The client identifier, secret, bearer token, provider source identifier, and raw payload were not printed or copied into evidence.
- The adapter is not registered in Web or Worker composition. Existing fixture/default execution therefore has no route to construct it or contact CDSE.

### Observed result

Against controlled HTTP responses, the adapter emitted the approved bounded OAuth and Sentinel-1 catalogue protocol, reused and invalidated tokens safely, rejected unsafe characters, identity/spatial mismatches, malformed or excessive data, accepted both valid STAC bounding-box forms, returned sanitised offers in deterministic order, and reduced external failures to closed diagnostic kinds. The explicit no-redirect live run then established that CDSE accepted the real local OAuth credentials and returned exactly one matching sanitised catalogue offer.

### Interpretation and limitation

This proves only that CDSE accepted the credentials and served one bounded Sentinel-1 catalogue result through the adapter. It is not evidence of imagery acquisition, Process API execution, a confirmed live order, Worker/Web composition, selected-offer persistence, preview rendering/storage, provenance persistence, customer result presentation, browser behaviour, repeatable performance, deployment, or real failure handling. The single `823 ms` observation is factual timing, not a benchmark. Consequently, `AT-LIVE-01` remains partial and `AT-LIVE-02`/`FR-21` remain unproven.

### Impact and next action

`DEV-09D` removes the former dashboard-access, OAuth-compatibility, and missing-catalogue-adapter blockers without weakening the fixture demonstration. The next implementation boundary is the safe Process API/preview-storage/provenance design followed by separately controlled order/lifecycle wiring. The local credentials remain outside the repository; the catalogue adapter remains unregistered and fixture mode remains default.

## LOG-2026-11-13-02 — Bounded CDSE Sentinel-1 preview acquisition and opaque storage proven

**Phase/task:** Phase 4 controlled live-provider implementation, `DEV-09E`\
**Specification trace:** `US-04` AC1–AC2 and AC4–AC5; `FR-06`, `FR-07`, `FR-15`, `FR-21`; `QR-02` to `QR-04`, `QR-08`, `QR-09`; partial `AT-LIVE-01..04`, `AT-CFG-01`, `AT-CTL-01`\
**Thesis theme:** Test-driven external integration, selected-source provenance, bounded preview storage, and claim control\
**Environment:** Local `feature/copernicus-preview-acquisition`; .NET SDK `10.0.402`; xUnit; controlled `HttpMessageHandler`; filesystem preview-store temporary roots; one separately authorised `Category=LiveCopernicusPreview` run; owner-created backend OAuth values remained only in local Worker User Secrets. No customer order, result persistence, Worker/Web registration, deployment, native product download, Sentinel-2 request, or committed preview artefact is claimed.

### Question or hypothesis

Can the unregistered provider acquire one human-readable Sentinel-1 preview for its selected catalogue offer, prove that the returned imagery belongs only to that offer, and store it without leaking a provider payload or filesystem path—while fixture composition remains unchanged?

### Method or change

The existing catalogue request now filters and validates Sentinel-1 GRD discovery to IW acquisition mode, dual polarisation, and high resolution. Before Process acquisition, the adapter verifies that the selected offer uses the permitted identifier grammar, falls inside the original trusted inclusive date range, and spatially overlaps the trusted AOI. It then fixes the Process endpoint and sends a server-owned 256×256 request for the selected offer's UTC acquisition day. The request uses `sentinel-1-grd`, IW/DV/HIGH, most-recent mosaicking, gamma-zero ellipsoid backscatter, orthorectification, and the Copernicus 30 m DEM. Its fixed evalscript renders VV plus `dataMask` and projects only `sentinel1ProductId`, exact tile time, and whether any rendered pixel had valid data into user metadata; no browser-controlled URL or evalscript enters the request.

The complete Process response is capped at 2 MiB and must be `application/x-tar`. A dedicated non-eager parser accepts only two regular members named exactly `default.png` and `userdata.json`; it rejects missing, extra, duplicate, linked, path-qualified, malformed, declared-oversize, or oversized entries before copying their data. Valid metadata with no products or no valid rendered pixels becomes typed no-data; an undocumented `204` fails as malformed. Otherwise every projected source identifier and exact UTC acquisition time must match the selected offer and trusted date range before any preview reaches storage.

A new `IProviderPreviewStore` keeps preview bytes outside the provider outcome. Its filesystem implementation accepts only `image/png`; validates chunk framing/order/types, CRCs, an exact 256×256 RGBA8 header, contiguous IDAT data, bounded zlib scanlines/filter bytes, and final IEND; then canonically re-encodes only those decoded scanlines so compressed trailing data cannot survive. It keeps the bounded input and canonical rewrite on one exclusive temporary handle, uses private Unix root/file permissions, and atomically publishes a random lowercase-hex name. Callers receive only `preview://v1/{token}.png`. Reads accept only that exact reference grammar, reject reparse points and excessive content, and return the revalidated canonical PNG. Rejected writes and cancellation remove partial temporary files.

The implementation began with the expected compile-red boundaries: storage tests could not resolve the new store types (`CS0246`), and acquisition tests could not call a five-argument provider constructor (`CS1729`). The smallest storage and Process adapter implementations then made the focused cases green.

### Evidence

- The focused provider/process/storage suite passed `97` tests with `0` failures. It covers the existing OAuth/catalogue contract plus IW/DV/HIGH filtering; exact Process headers/body and rejection when trusted bounds cannot admit 256×256; selected-offer date/spatial validation; typed no-data/valid-pixel semantics; all closed HTTP classes including undocumented `204`; token invalidation; timeout/caller cancellation; response type/size bounds; unsafe and declared-oversize TAR shapes; malformed/empty/mismatched/multiple-source metadata; preview-store rejection/unavailability; opaque-reference and hostile-file-metadata validation; bounded exact-dimension canonical PNG write/read; trailing-IDAT removal; traversal/reparse-point refusal; private Unix modes; and cleanup after rejected or cancelled writes.
- The safe non-PostGIS/non-live solution regression passed `396` tests with `0` failures: `62` Domain, `216` Infrastructure, and `118` Web. The Release build completed with `0` warnings and `0` errors, and the client coverage command passed. The `396` count deliberately excludes the separately gated PostGIS and live categories rather than implying they ran as default dependencies.
- The final separately gated `Category=LiveCopernicusPreview` check passed `1` test with `0` failures. It performed the fixed bounded IW/DV/HIGH catalogue lookup, acquired the returned offer through the Process API, and validated/canonically re-encoded/reread one 256×256 PNG of `28,668` bytes in `1,120 ms`.
- The live check used a unique operating-system temporary root, found no partial `.tmp` file, removed the complete root in `finally`, and verified that the directory no longer existed. No preview image was committed.
- Live output contained only dimensions, byte count, and duration. It did not print the client identifier, secret, bearer token, provider source identifier, opaque preview reference, raw metadata/archive, storage root, or local path.
- The adapter, HTTP client, and preview store remain absent from Web and Worker composition, so default fixture operation has no route to contact CDSE or expose the preview.

### Observed result

Against controlled inputs, the provider now emits one fixed bounded Process request, admits only an archive whose projected provenance matches the selected offer, and returns a typed success carrying safe metadata plus an opaque app-managed preview reference. Unsafe external or storage outcomes fail closed. The explicit live run established that CDSE accepted the fixed Sentinel-1 request and returned a valid 256×256 PNG that survived the same archive, provenance, storage, and reread boundaries before cleanup.

### Interpretation and limitation

This is real Process API and temporary preview-storage evidence, and it advances the acquisition/storage portion of `AT-LIVE-01`/`AT-LIVE-02` and `FR-21`. It is not an end-to-end `US-04` result. No confirmed customer order selects the live adapter; no Worker claims or advances a live investigation; no database stores the live result, opaque preview reference, or selected-offer provenance; and no authorised customer page serves it. The `1,120 ms` value is one factual observation covering the bounded catalogue-plus-preview path, not a benchmark. The canonical PNG is a human-readable SAR preview, not a native Sentinel product and not evidence of vessel detection. Sentinel-2, retry automation, quota/retention automation, deployment, and infrastructure configuration remain outside this slice and must be resolved before registration.

### Impact and next action

`DEV-09E` removes the Process-protocol and safe local-preview-store unknowns without weakening the fixture demonstration. The next separately controlled slice must reconcile fixture-only result fields, persist success from the immutable selected offer, serve the opaque preview through an authorised source-aware result boundary, and only then consider Worker/Web/live-order composition. Keep live mode opt-in, keep credentials in server-side secrets, and do not introduce native download, Sentinel-2, deployment, or customer live access without their own approved scope and evidence.

## LOG-2026-11-16-01 — Live-result persistence seam proven without application wiring

**Phase/task:** Phase 4 controlled live-provider implementation, `DEV-09F-A`\
**Specification trace:** `US-04` AC1–AC4; `FR-04`, `FR-06` to `FR-08`, `FR-15`, `FR-21`; `QR-02` to `QR-04`, `QR-08`, `QR-09`; partial `AT-LIVE-01..04`, `AT-CTL-01`\
**Thesis theme:** Aggregate linkage, source-specific invariants, safe provenance persistence, and claim control\
**Environment:** Local `feature/copernicus-result-boundary`; .NET SDK `10.0.402`; xUnit; synthetic `IInvestigationDataProvider`; one separately named disposable `postgis/postgis:17-3.6` container on `127.0.0.1:54339`; no CDSE request, credential access, Worker/Web registration, customer live route, deployment action, or retained preview artefact

### Question or hypothesis

Can a typed provider terminal outcome be applied to exactly one linked live order and selection, persist only safe selected-offer provenance, and round-trip through PostGIS without exposing the unfinished live provider to the application or disturbing the fixture demonstration database?

### Method or change

The fixture-only persistence fields were first made source-specific. An exact `fixture` selected offer requires an opaque fixture outcome and an exact `fixture` result requires a marker-set ID. Exact `live` requires both fields to be `null`; unknown or mixed source shapes are rejected. The fixture marker catalogue now returns no markers when the source is not exact fixture or no marker set exists. `Investigation.CompleteSucceeded` independently refuses a result whose source mode differs from the investigation, leaving the investigation in `Processing` with no result.

The unregistered `ProviderTerminalOutcomeProcessor` no longer accepts an independent investigation, selected-offer snapshot, or caller-created acquisition request. It receives one tracked `PurchaseOrder` and one persisted selection while its bounded `ProviderRequestBounds` are constructor-injected. Before provider contact it requires the investigation to belong to that order, the order to reference that selection, the order and selection organisations to match, exact live source modes, one selected Sentinel-1 collection, a valid inclusive range of at most 31 days containing the selected acquisition day, and a valid hole-free SRID-4326 persisted polygon. It deliberately permits a same-organisation Analyst-owned order for a Buyer-owned selection, preserving the established checkout rule. Only after those checks does it reconstruct the provider offer, WGS84 AOI, date range, and complete acquisition request internally.

Typed no-data and closed failures use the existing terminal lifecycle and allow-listed diagnostic recorder. A success must have the approved lowercase-hex result ID and `preview://v1/...png` reference, exact selected source/time, `image/png`, a positive byte count within the injected limit, and the fixed statement that no vessel-detection analysis ran. Persisted source identifier/time are copied from the immutable selected offer, not free provider output. `InvestigationResult.CreateLive` independently enforces the opaque formats, safe source-identifier grammar, UTC, fixed summary, exact live source, and null fixture marker set.

The real-database test manually creates one linked tracked live selection/order, starts its investigation acquiring, invokes the processor through a synthetic recording provider, explicitly saves, reloads, and checks the aggregate plus lifecycle events. The test database is recreated because the current project still uses `EnsureCreatedAsync`; that is disposable-schema evidence, not migration compatibility.

### Evidence

- Warning-as-error Release build completed with `0` warnings and `0` errors; `dotnet format --verify-no-changes` and `git diff --check` passed during local verification.
- Domain verification passed `88` tests, including source-specific selected-offer/result construction and the result/investigation source-match invariant.
- Focused processor/model/marker verification passed `53` tests. Negative cases prove mismatched selection/organisation/source/collection/date/SRID/hole context fails before provider contact, while the positive Analyst-owned/same-organisation Buyer-selection case remains permitted.
- The ordinary offline regression passed `236` Infrastructure tests and `117` Web tests with PostGIS and both live categories explicitly excluded. `npm run test:client:coverage` passed. No live category was enabled.
- The focused `ProviderTerminalOutcomePersistenceTests` PostGIS command passed `1/1` in about four seconds against the temporary port-`54339` container. The pre-existing demo container/database on port `54329` was neither reset nor contacted. The temporary container was stopped and automatically removed afterward.
- The PostGIS assertion reloads one result with the immutable selected source identifier/time, opaque preview reference, fixed safe summary, null fixture marker/outcome fields, and ordered `Queued`, `Acquiring`, `Processing`, `Succeeded` events. Sequential replay makes no second provider call or result.

### Observed result

The persistence seam now rejects cross-wired order/selection context before I/O, preserves the valid same-organisation Analyst purchase model, and can apply typed no-data, failure, or strictly validated success to the tracked live aggregate. One synthetic success survived an explicit PostGIS save/reload with provenance taken from the immutable selected offer and without fixture-only fields. The fixture processor, Web routes, Worker composition, and default source policy were not changed.

### Interpretation and limitation

This is not evidence that a confirmed customer order reached CDSE or that the earlier real live preview was persisted. The test provider is synthetic and the tracked order/selection are constructed for the test. The processor validates result/reference grammar, size, source/time equality, and the fixed summary; it does not re-read preview content or prove deterministic result-ID derivation. Conditional nullability is enforced by domain factories rather than database cross-field constraints, and recreating the disposable schema does not prove an existing database can be upgraded. No provider/processor is registered in Worker or Web, no authorised customer page serves a live preview, and no browser, deployment, native product, Sentinel-2, retry, concurrency, or retention claim is made.

### Impact and next action

`DEV-09F-A` closes the narrow model/provenance/persistence design gap identified after `DEV-09E` without weakening fixture-first operation. A later separately authorised slice must add migration/evolution planning, load a confirmed live order/selection through a worker boundary, compose the guarded provider and persistence transaction safely, and implement source-aware authorised presentation before any customer live flow can be claimed.

## LOG-2026-11-16-02 — Guarded operational-schema evolution proven

**Phase/task:** Phase 4 controlled live-provider implementation, `DEV-09F-B`\
**Specification trace:** `US-04` AC1–AC4; `FR-04`, `FR-06` to `FR-08`, `FR-15`, `FR-21`; `QR-02` to `QR-04`, `QR-08`, `QR-09`; partial `AT-LIVE-01..04`, `AT-CTL-01`\
**Thesis theme:** Evolution safety, immutable schema evidence, data preservation, and controlled operational change\
**Environment:** Local `feature/operational-schema-migrations`; .NET SDK `10.0.402`; EF Core tooling `10.0.13`; xUnit; one separately named disposable `postgis/postgis:17-3.6` container on `127.0.0.1:54349`; the fixture site/demo database remained on port `54329` and was not contacted; no CDSE request, credential access, Worker/Web live registration, automatic migration, production upgrade, deployment action, or customer live route

### Question or hypothesis

Can the exact pre-live operational schema be adopted into EF migration history and evolved to permit source-specific live nulls without losing existing fixture records, accepting unknown drift, or touching the running demonstration database?

### Method or change

Added `20261116143713_InitialOperationalSchemaBaseline`, generated from the pre-`DEV-09F-A` model where the selected-offer fixture outcome and result marker-set fields are required. Added `20261116143740_AllowLiveSourceSpecificNulls`, whose forward change only drops `NOT NULL` from those two source-specific fields. Its reverse path first checks for live nulls and refuses to restore fixture-only constraints if any exist; it does not fabricate empty fallback values.

Added a repository-local EF tool manifest, design-time operational-context factory, and the explicit `OperationalSchemaBaselineAdopter`. The adopter does not fingerprint the evolving current model. It resolves the immutable baseline migration's target model and recorded EF product version, then compares PostgreSQL catalogue metadata for exactly the six managed tables: table persistence and RLS/forced-RLS state, columns, store types, nullability, defaults, identity/generated flags, primary/unique-key deferrability and validation, secondary-index access methods/readiness/validity, foreign-key target schema/update/delete/match/validation metadata, and the EF history shape. It runs inside a serializable transaction with a transaction-scoped advisory lock and table locks. Only an exact legacy schema with absent or exact-empty history may receive the baseline history entry; unknown schema/history drift rolls back without mutation. The integration proof creates that legacy schema from frozen pre-migration DDL independent of both the migrations and current model.

This is a code-level explicit boundary only. Neither Web nor Worker registers or invokes the adopter or `Database.Migrate` at startup, and no command-line adoption runner exists yet. Direct `dotnet ef database update` is appropriate for an empty database or one already managed by this migration history. It must not be aimed at an older `EnsureCreated` database until a separately implemented runner invokes the guarded adopter during planned downtime after backup and verification.

### Evidence

- The full formatter verification passed before review hardening, the final targeted formatter verification covered every changed C# path, and the Release solution build passed with `0` warnings and `0` errors under `--warnaserror`.
- Default fixture-first regression remained green without a database or live-provider opt-in: Domain `88` passed; Infrastructure `254` passed with `43` explicit PostGIS/live tests skipped; Web `117` passed with `18` PostGIS tests skipped. The client coverage command also passed.
- The focused operational-schema/profile command passed `29` tests with `0` failures against only the separately named `darkvessels_migration_test` database on temporary port `54349`; the profile requires that exact database, loopback host, and port.
- EF tooling reported no pending model change after the two migrations, and `git diff --check` passed.
- The first hosted Sonar quality gate identified rule `S2068` on the non-connecting design-time factory's literal dummy password. The placeholder password field was removed instead of suppressing the rule; no credential value replaced it.
- Empty-database coverage applies both migrations, persists one valid live selection/order/investigation/result whose fixture-only fields are null, and proves reapplying latest is a no-op.
- Legacy coverage creates the pre-migration `EnsureCreated` shape from frozen historical DDL with no migration history, seeds fixture selections, orders, investigations, results, lifecycle events, and worker heartbeat, invokes the guarded adopter, applies the nullable delta, and proves every fixture record plus its non-null fixture fields survived.
- The same upgraded schema then accepts the live null-field shape, so the compatibility test covers both preservation and forward use.
- The first consolidated frozen-DDL run exposed a stale Npgsql PostGIS type OID after recreating the database; the test helper now reloads PostgreSQL types after installing the frozen schema, and the complete rerun passed.
- Negative tests reject either source-specific column already being nullable, missing/unexpected managed objects, malformed history schema, unknown history entries, a wrong product version, unlogged table persistence, enabled RLS, and forced RLS before history mutation. The real-PostGIS drift cases leave no history table.
- A fixture-only down migration preserves the records and restores both required source-specific columns. A down-migration attempt after live rows exist raises the explicit guard and leaves both migrations, the live order/result, and nullable schema intact. A separate attempt to move the adopted baseline to migration `0` is also rejected before any legacy table or row can be dropped.

### Observed result

The project now has a tested operational migration chain for new databases and a fail-closed adoption mechanism for the exact known pre-live schema. Seeded fixture records survive adoption and the nullable delta; the resulting schema persists live records without fixture outcome or marker values. The isolated proof did not connect to or upgrade the running fixture demonstration database.

### Interpretation and limitation

This is migration/adoption compatibility evidence, not a production upgrade. The adopter has no CLI or startup registration, so an operator cannot accidentally trigger it through normal Web/Worker startup; an explicit planned-downtime runner and backup/restore procedure remain required before using it outside the isolated test. The verifier intentionally ignores unrelated tables but requires exact agreement for all six managed operational tables. The database still does not enforce every fixture/live cross-field rule as a check constraint; domain factories remain authoritative. No confirmed live customer order, Worker transaction, provider composition, real CDSE result persistence, authorised live preview page, preview-file compensation/retention, poison-work quarantine, browser test, deployment, native download, or Sentinel-2 support is proven.

### Impact and next action

`DEV-09F-B` removes the known schema-compatibility blocker without weakening fixture-first startup. The next bounded slice is an unregistered confirmed-live-order Worker transaction that fresh-loads the order, selection, and lifecycle events and prevents duplicate provider calls. After that, add source-aware authorised live-result presentation. Opt-in application composition must remain later until preview cleanup/retention and malformed-work quarantine are designed, and the explicit migration-adoption runner must be completed before any non-disposable upgrade.

## LOG-2026-11-16-03 — Lightweight separated container runtime proven locally

**Phase/task:** Phase 3 predeployment foundation, `DEV-11A`; early quality infrastructure, `CI-01`\
**Specification trace:** `QR-03`, `QR-04`, `QR-09`, `QR-13`, `QR-16`; partial `DV-DEP-01`\
**Thesis theme:** Shift-left operations, service isolation, lightweight runtime images, and reproducible fixture deployment\
**Environment:** Local `feature/containerized-runtime-topology`; Docker Desktop `desktop-linux`; pinned .NET SDK `10.0.402`, ASP.NET runtime `10.0.13-noble-chiseled-extra`, .NET runtime `10.0.13-noble-chiseled-extra`, and `postgis/postgis:17-3.6`; separately named disposable Compose project; fixture policy only; no CDSE request, credential access, live-provider registration, native satellite download, production database upgrade, image registry, remote host, or Hetzner action

### Question or hypothesis

Can Web, Worker, and PostGIS be packaged as independently restartable services with small non-root application images, while keeping operational migration explicit and moving the same deployment checks into pull-request feedback?

### Method or change

Added a multi-stage root `Dockerfile` with one shared restore/source graph and separate Web, Worker, and Migrator publish/final stages. Build tooling remains in the pinned SDK stage; the final application images use only pinned chiseled runtime layers and published output. A narrow `.dockerignore` excludes repository metadata, tests, documentation, local secrets, data, build output, coverage, and Node dependencies from the runtime build context.

Added Compose services for Web, Worker, and PostGIS plus a one-shot Migrator under the explicit `maintenance` profile. Web and Worker share only the internal data network with PostGIS and have a separate egress network for later authorised provider work; PostGIS publishes no host port. Application containers run as non-root with read-only root filesystems, all capabilities dropped, privilege escalation disabled, bounded `tmpfs`, CPU, memory, process, graceful-stop, and rotated-log limits. Web keeps Data Protection keys in a dedicated named volume. The PostGIS wrapper adds only the fresh-volume script that creates the separate Identity database and explicitly selects the upstream non-root `postgres` runtime user.

The Migrator reads only the operational connection string, rejects unknown arguments before database access, optionally exposes the previously guarded exact-schema adopter through `--adopt-legacy-baseline`, applies EF migrations, and emits only fixed safe status text. Web and Worker still never migrate during startup. The adoption switch remains a planned-downtime operation after target, backup, and schema review, not an ordinary container-start command.

Added an independent `Containerize` CI job that validates Compose, builds all four images, enforces application image size/non-root/no-SDK gates, starts fresh PostGIS, runs the explicit Migrator, starts separate Web/Worker containers, verifies liveness/readiness and container presence, and removes the disposable project and volumes even after failure. Added the local runbook, topology, remaining deployment gaps, and the Danish thesis decision paragraph to the architecture documentation.

### Evidence

- Compose configuration resolution passed from `.env.example`, which contains only replaceable local demonstration values; no real secret entered an image or repository file.
- The first local smoke exposed three operational defects before PR: a macOS bind-mounted PostGIS initialization script failed with `Resource deadlock avoided`, the fixture seed password lacked the required character composition, and the chiseled Npgsql runtime attempted unavailable GSS support. The initialization script was moved into the tiny PostGIS wrapper image, the example password was corrected, and the internal PostgreSQL connections explicitly disable GSS encryption for this isolated Compose network. The clean rerun passed.
- Runtime image inspection measured Web at `83 MiB`, Worker at `55 MiB`, and Migrator at `55 MiB`, below their `150/110/110 MiB` ceilings. All three declare non-root user `1654`, and `dotnet --list-sdks` returns no installed SDK. The PostGIS wrapper declares user `postgres`; a separately named fresh-volume check became healthy and created both the operational and Identity databases under that configuration.
- A fresh isolated PostGIS volume became healthy. The explicit Migrator returned success twice against the same database, proving repeat execution is idempotent. Separate Web, Worker, and PostGIS containers then started; `/health/live` returned healthy and `/health/ready` reported both `database` and `worker` healthy.
- A Web-only restart left the Worker and PostGIS services running and readiness returned healthy. A second Docker Desktop-visible smoke reproduced the separated stack on loopback port `5075`; its initial `5065` attempt correctly failed because that host port was already occupied, without affecting the existing application on `5055`.
- The EF model snapshot reported no pending model change. The warning-as-error Release solution build passed with `0` warnings and `0` errors.
- Safe default regression explicitly excluded real PostGIS and live Copernicus categories: Domain `88` passed; Infrastructure `256` passed with one named live preview test skipped; Web `117` passed. `npm run test:client:coverage` passed. No reset-heavy test contacted the running local demonstration database.
- `git diff --check` passed. Docker Desktop was opened for direct inspection of the three running services and the containerized site was opened at `http://127.0.0.1:5075`.
- The first hosted PR `#39` revision `c355d9e` passed Verify, Containerize, and Sonar analysis, but its published SonarCloud quality gate failed with Reliability `C` and Security `B`. The repair retained the gate: the Migrator moved from the global namespace to `DarkVessels.Migrator`, asynchronous execution stopped using synchronous console writes, the PostGIS wrapper explicitly selected `USER postgres`, and the image-verification script added a non-root PostGIS assertion.
- Repair revision `b912426` passed all five reported PR checks: Verify, Containerize, Sonar analysis, the published `SonarCloud Code Analysis` quality gate, and CodeRabbit. This is hosted verification of the disposable container contract, not registry or remote deployment evidence.

### Observed result

DarkVessels now has a reproducible fixture topology in which Web, Worker, and PostGIS are independently visible and restartable and database evolution is a deliberate one-shot operation. The application runtime images are small, non-root, and free of the SDK. The same contract passed as an independent hosted CI job, so configuration, image, migration, and health defects can fail before merge.

### Interpretation and limitation

This is local and hosted-CI predeployment evidence, not a registry or deployment result. The PostGIS image is necessarily larger than the application images because it contains the spatial database runtime; it is isolated as its own service rather than copied into either .NET image. The local Web Data Protection volume is persistent but not encrypted at rest, Web and Worker currently use one demonstration database role, and the stack has no reverse proxy, TLS, DNS, firewall, registry digest, remote secret injection, backup/restore, rollback, or recovery-time proof. The documented resource limits are guardrails, not performance measurements.

The container work does not add Sentinel-2 or reuse optical cloud-percentage filtering for Sentinel-1, where that filter would be scientifically inappropriate. The existing data optimization remains source-side AOI/date/IW-DV-HIGH filtering plus a clipped 256×256 Process API preview; no full native Sentinel product is stored in an application container or local volume.

### Impact and next action

`DEV-11` moves from blocked to in progress with its local and hosted-CI container foundation verified. The remaining owner-present deployment slice must decide registry/digests and target architecture, create separate deployment secrets and least-privilege roles, add TLS/firewall/DNS where applicable, and prove backup/restore, stop/start, restart, rollback, and recovery on Hetzner. The separate live-provider plan remains unchanged: confirmed-order Worker wiring, source-aware result presentation, retention/compensation, and poison-work quarantine must be completed before any customer live path is enabled.

## LOG-2026-11-16-04 — Stored accounts, bounded login continuity, and saved-order reuse proven locally

**Phase/task:** Phase 2 fixture identity and durable purchase refinement, `DEV-02C`\
**Specification trace:** `US-00` AC6, `US-16` AC1; `FR-18`, `FR-27`, `FR-28`; `QR-01`, `QR-03`, `QR-07`, `QR-12`, `QR-14`; `AT-AUTH-05`, `AT-ORD-01`, `AT-CHK-01`\
**Thesis theme:** Durable customer state, explicit authentication continuity, container replacement, and claim control\
**Environment:** Local `feature/persistent-accounts-orders`; .NET SDK `10.0.402`; ASP.NET Core Identity; PostgreSQL/PostGIS; xUnit; the existing isolated Compose project on `127.0.0.1:5075`; one separately named disposable ordinary integration database on `127.0.0.1:55429`; no live Copernicus call, credential disclosure, production Identity migration, remote deployment, or destructive test against the running demonstration database

### Question or hypothesis

Are fixture accounts and purchase orders actually durable database records, and can an explicit persistent-login choice improve continuity without storing a plaintext password or turning every login into a long-lived session?

### Method or change

The running isolated Compose databases were first inspected with read-only aggregate queries. Before this change they already contained one operational purchase order, one selection, six Identity users, and three Identity roles. The application therefore did not need an in-memory-to-database rewrite: accounts were already stored by ASP.NET Core Identity in `darkvessels_identity`, while selections and orders were stored in the operational `darkvessels` database. The continuity defect was narrower: both login and fixture-demo registration always passed `isPersistent: false`, so the protected Identity cookie ended with the browser session even though the account and orders remained in PostgreSQL.

Login and registration now show an unchecked `Keep me signed in on this device` control. Leaving it unchecked preserves the session-only behaviour. Selecting it requests an expiring protected Identity cookie with a configuration-derived lifetime; `Authentication:PersistentLoginDays` defaults to 30 in the local profile and fails startup outside the accepted `1..90` range. The application cookie remains HttpOnly and essential, uses SameSite Lax, slides only within the bounded lifetime, and follows the request's secure transport policy. It contains a protected authentication ticket rather than the password. Password validation remains inside ASP.NET Core Identity, whose database record stores the password hash; the application neither returns nor places the password in a cookie.

An antiforgery-protected POST-only `/account/logout` route was added. The shared authenticated navigation deliberately says only `Signed in` and `Sign out`, avoiding a new display-name, organisation, or role disclosure. GET logout is not an action. The order integration path was extended so a completely new HTTP client signs in after checkout and retrieves the already-persisted order index and detail rather than reusing the checkout client's cookie or in-memory state.

The existing Compose Web service was rebuilt and force-recreated without replacing PostGIS or removing named volumes. The Web image changed, liveness returned healthy, and the four read-only counts remained exactly one order, one selection, six users, and three roles afterward. This establishes persistence across a real Web-container replacement for the inspected local state. It does not establish recovery after deleting the PostgreSQL volume; `docker compose down -v` intentionally removes that local data.

### Evidence

- Test-first red evidence produced five expected failures: login/registration lacked the continuity control, a requested persistent cookie lacked an expiry, and the logout route returned `404`.
- The focused authentication/persistence suite then passed `30` tests with `0` failures. It covers unchecked session cookies, checked expiring cookies, the bounded policy, POST sign-out, GET no-action behaviour, and fixture-demo registration/session reuse without password echo.
- The complete ordinary Web suite passed `130` tests with `0` failures and `18` explicit PostGIS skips.
- The focused checkout persistence scenario passed `1/1` against a separately named disposable PostGIS service on port `55429`. It confirms checkout, starts a new client, authenticates again, and reads the previously stored order and protected detail.
- Port `54329` was occupied by an existing SSH tunnel. The test profile's ordinary PostGIS host port was made configurable and moved to `55429` for this proof; the tunnel, native application, persistent container stack, and running demonstration database were not stopped or reset. The temporary test profile and volume were removed afterward.
- The isolated Compose Web replacement returned a healthy `/health/live` response. Read-only counts were `orders=1`, `selections=1`, `users=6`, and `roles=3` both before and after replacement.
- The updated local login page was opened at `http://127.0.0.1:5075/account/login` for direct inspection; this is not formal automated browser or accessibility evidence.
- The final local gate passed: full Git object integrity had no corrupt or missing objects; formatter verification and the warning-as-error Release build passed; Domain passed `88/88`; ordinary Infrastructure passed `256` with `43` explicit PostGIS/live skips; ordinary Web passed `130` with `18` explicit PostGIS skips; client coverage and maintenance-profile Compose validation passed; and `git diff --check` reported no whitespace errors.
- PR `#41` implementation revision `1dc61a8` passed the hosted Verify and independent Containerize jobs, Sonar Analyze, the published `SonarCloud Code Analysis` quality gate, and CodeRabbit. This is hosted build/test/image/quality evidence for the fixture persistence slice; it is not deployment, production Identity migration, backup/restore, or browser evidence.

### Observed result

Customer accounts and confirmed demonstration orders are genuine PostgreSQL records, not page-local or process-local collections. A returning user can authenticate in a fresh client and recover the stored order through the same ownership-scoped query used by the application. The new continuity choice changes only the lifetime of the protected authentication ticket. It does not store the password, bypass credential validation, weaken order ownership, or convert fixture registration into a production account-management surface.

### Interpretation and limitation

The phrase “remember credentials” must distinguish three mechanisms. DarkVessels stores the account as an Identity user with a password hash; an optional protected cookie remembers the authenticated session for a bounded time; saving or autofilling the actual email/password is a browser password-manager function outside the application. The implementation addresses the first two and intentionally does not create a credential vault.

This is local fixture-profile persistence evidence, not production account readiness. Identity startup still relies on `EnsureCreatedAsync` rather than a reviewed production Identity migration chain. The local Data Protection volume survives normal container replacement but its keys are not encrypted at rest. Email confirmation, recovery, lockout policy, revocation/session inventory, rate limiting, organisation invitations, HTTPS-only deployed cookie proof, database backup/restore, remote restart/recovery, and formal browser accessibility execution remain incomplete. Deleting the named PostgreSQL volume deletes the local accounts and orders.

### Impact and next action

`DEV-02C` closes the observed login-continuity gap and adds direct evidence that stored users can recover stored orders after a fresh authentication and Web-container replacement. The next persistence hardening slice should introduce a controlled Identity migration history and tested backup/restore procedure before remote deployment, then add production account lifecycle controls without broadening the current fixture-demo registration policy.

## LOG-2026-11-17-01 — Atomic live-order Worker transaction proven without application composition

**Phase/task:** Phase 4 controlled live-provider implementation, `DEV-09F-C`\
**Specification trace:** `US-04` AC1–AC5; `FR-04`, `FR-06` to `FR-08`, `FR-15`, `FR-21`; `QR-02` to `QR-04`, `QR-08`, `QR-09`; partial `AT-LIVE-01..05`, `AT-CTL-01`\
**Thesis theme:** Durable worker claims, replay/concurrency control, safe terminal outcomes, and bounded failure semantics\
**Environment:** Local `feature/confirmed-live-worker-transaction`; .NET SDK `10.0.402`; xUnit; controlled in-memory provider; separately named disposable PostGIS Compose project through the already-running Colima Docker daemon at `127.0.0.1:55449`; no CDSE request, credential access, Worker/Web live registration, customer live route, retained preview artefact, deployment action, or change to the demonstration database

### Question or hypothesis

Can one Worker-facing boundary atomically claim a confirmed live order from persisted queued state, prevent a concurrent/replayed delivery from calling the provider again, reconstruct the request only from trusted persistence, and durably apply the controlled terminal outcome?

### Method or change

The first test was compile-red with `CS0246`, confirming that `ConfirmedLiveOrderWorkerTransaction` did not exist. The new Infrastructure-only boundary accepts only EF options, the existing unregistered `ProviderTerminalOutcomeProcessor`, and a clock. It accepts neither an order/selection/investigation identifier nor a browser/provider request.

It uses a short read-committed PostgreSQL transaction and `FOR UPDATE SKIP LOCKED` to select one exact-`live`, `Queued` investigation. After loading its events it records `Acquiring`, saves, and commits before provider I/O. A new context then reloads the order, selected-offer snapshot, linked selection, investigation, and events. The existing processor reconstructs the bounded provider request and applies only typed success, no-data, or closed failure outcomes; `SaveChanges` persists the resulting terminal event and, on success, the safe result in one database transaction.

The claim deliberately persists before provider I/O. If cancellation, an untyped exception, or terminal persistence failure happens afterwards, the database record remains `Acquiring` and a later delivery does not replay the provider. Preview compensation, retention, and poison-work quarantine remain intentionally unimplemented and the boundary is not registered into either application composition.

### Evidence

- The initial focused test command failed only with the expected missing-type `CS0246`; it passed after implementation.
- Five focused `ConfirmedLiveOrderWorkerTransactionTests` passed sequentially against the isolated `darkvessels_test` database: success plus replay no-op, two-worker concurrent claim exclusion, typed no-data, a typed timeout failure with only safe category/code, and an untyped post-claim exception with no provider replay.
- The full ordinary Infrastructure `Category=PostGIS` profile completed successfully against the same isolated database. Migration/adoption-profile cases remained explicitly skipped because they require their separate dedicated migration database and this slice does not change migrations.
- Required local verification passed: formatter verification; warning-as-error Release build with `0` warnings and `0` errors; Domain `88/88`; ordinary Infrastructure `256` passed with `48` explicit PostGIS/live skips; Web `130` passed with `18` explicit PostGIS skips; and `git diff --check` found no whitespace errors.
- The first attempted database run used the unavailable `desktop-linux` Docker context and received connection refusals on the dedicated port. Inspection found the existing Colima daemon; the final test used only its new `darkvessels-live-worker-transaction-test` Compose project and port `55449`. That container and its project network were removed after verification; the existing demonstration and smoke containers were not stopped, reset, or removed.

### Observed result

The transaction claims one persisted live investigation exactly once before it calls the provider. The controlled concurrency test proves the second Worker receives no work while the first claim is active, and later replays observe non-queued work. Safe provider outcomes persist their expected terminal state, while an untyped post-claim fault cannot create a duplicate provider effect.

### Interpretation and limitation

This is a controlled local PostGIS proof, not a real Copernicus or customer-flow result. The test order is explicitly prepared through the domain factory; the Web application still cannot create a live selection/order and neither Web nor Worker resolves this transaction or the real adapter. A result preview can remain unreferenced if provider storage succeeds and terminal persistence later fails; no compensation/cleanup policy, retention process, or poison-work quarantine exists yet. The retained `Acquiring` state is a deliberate no-duplicate-call boundary, not a recovery mechanism.

### Impact and next action

`DEV-09F-C` closes the atomic claim/fresh-reload foundation for a future live Worker path while preserving the fixture-first composition. The next separately scoped work is source-aware authorised live-result presentation and the operational decisions/tests for preview compensation, retention, and malformed/poison-work quarantine. Only after those safeguards may an explicit owner-approved change consider application composition; no live network check is authorised by this slice.

## LOG-2026-11-17-02 — Source-aware live-result presentation remains safe without live-store composition

**Phase/task:** Phase 4 controlled live-provider implementation, `DEV-09F-D`\
**Specification trace:** `US-04` AC2; `US-07` AC1–AC3; `FR-08` to `FR-10`, `FR-21`, `FR-24`; `QR-03`, `QR-11`, `QR-12`, `QR-14`; partial `AT-LIVE-02`, `AT-RES-01..02`, `AT-MAP-03`\
**Thesis theme:** Source provenance, ownership-scoped presentation, and secure default capability composition\
**Environment:** Local `feature/live-result-presentation`; .NET SDK `10.0.402`; ASP.NET Core test host; xUnit; a fresh separately named disposable PostGIS Compose project through the already-running Colima daemon at `127.0.0.1:55450`; no CDSE request, credential access, preview filesystem store, Worker/Web provider registration, deployment action, or retained test container

### Question or hypothesis

Can the customer result route distinguish a persisted safe live preview from a fixture simulation while preserving the existing ownership boundary and ensuring opaque storage identifiers cannot become browser-visible paths or URLs?

### Method or change

The first focused HTTP test was red: a valid synthetic completed live aggregate rendered the fixture heading because the result page treated every successful result as a fixture. The page model now derives a source-aware presentation state. Fixture results retain the existing fixture title, simulated notice, protected embedded preview, and trusted marker map. Live results use a distinct Sentinel-1 preview title, show only the already safe persisted provenance/timing and fixed non-detection summary, and state that no vessel-detection analysis or markers are available.

The customer-facing view model has no result ID or preview-reference member. The Razor page therefore cannot emit the persisted `cdse-preview-…` identifier or `preview://v1/...` key. The fixture preview provider remains the only Web composition. A live result's protected preview route calls that fixture-only boundary and returns the same safe `404` as an unavailable preview; it does not infer a path, create a storage root, read a file, or instantiate a provider.

### Evidence

- The focused ordinary `ResultDetailsTests` suite passed `9/9`, including the initial red-to-green live result contract and the protected live preview `404` assertion.
- One tagged real-PostGIS Web test passed against a fresh `darkvessels-live-result-presentation-test` project: the Buyer owner and same-organisation Analyst received the safe live page, while an unowned same-organisation Buyer received the usual safe `404`. The page and preview response contained neither the opaque preview reference nor the result identifier, and no fixture map was present.
- The first attempt against a pre-existing reusable test database revealed that it used the pre-live `EnsureCreated` shape and rejects nullable live fixture fields. Its reset affected only that disposable test database; no demo, smoke, or application container was used afterwards. The successful proof used the fresh dedicated current-model container, which was removed together with its network and volume after the test.
- Final local verification passed: formatter verification; warning-as-error Release build with `0` warnings and `0` errors; Domain `88/88`; ordinary Infrastructure `256` passed with `48` explicit PostGIS/live skips; ordinary Web `131` passed with `19` explicit PostGIS skips; client-script coverage; and `git diff --check`. A separate fresh Web-only PostGIS regression project passed all `19/19` tagged scenarios after the reset-heavy Infrastructure profile was kept on its own disposable database.

### Observed result

The route now accurately separates simulation from a persisted live Sentinel-1 preview without implying a vessel-detection conclusion. Access remains constrained by the existing authoritative purchase-order filter, and an unavailable live preview fails closed rather than exposing an opaque reference or filesystem capability.

### Interpretation and limitation

This is presentation of a synthetic persisted result, not end-to-end live acquisition. The application still cannot create a live customer order, resolve the confirmed-live Worker transaction, or serve live preview bytes. The safe `404` is a deliberate absence of composition, not evidence that a retained preview can be delivered. Preview compensation/cleanup, retention, malformed/poison-work quarantine, actual live image delivery, browser accessibility, production migration, and deployment remain unproven.

### Impact and next action

`DEV-09F-D` closes the source-aware protected rendering prerequisite while preserving fixture-first behaviour. The next unlocked live reliability work is an explicit, testable preview-compensation/retention decision followed by malformed/poison-work quarantine; only then can an owner-approved application-composition change be considered.

## LOG-2026-11-17-03 — Orphaned live-preview compensation proven without retention or composition

**Phase/task:** Phase 4 controlled live-provider implementation, `DEV-09F-E`\
**Specification trace:** `US-04` AC2–AC5; `US-10` design boundary; `FR-04`, `FR-08`, `FR-15`, `FR-17`, `FR-21`; `QR-03`, `QR-04`, `QR-08`, `QR-09`; partial `AT-LIVE-02`, `AT-CTL-01`\
**Thesis theme:** Bounded failure compensation, opaque storage safety, and replay prevention\
**Environment:** Local `feature/live-preview-retention`; .NET SDK `10.0.402`; xUnit; synthetic provider; fresh separately named disposable PostGIS Compose project at `127.0.0.1:55454` through the already-running Colima daemon; no CDSE request, credentials, application composition, customer live-preview route, retained test container, demo-database access, or deployment action

### Question or hypothesis

When the live provider has stored a safe opaque preview but the terminal database save fails, can the unregistered worker remove only that now-unreferenced file while preserving the durable no-replay boundary and the original persistence error?

### Method or change

The first focused filesystem tests were added before the store exposed deletion, making the new contract compile-red. `IProviderPreviewStore` now has `DeleteAsync`; the filesystem implementation accepts only the existing exact lowercase `preview://v1/{64-hex}.png` grammar, revalidates the private non-reparse root, refuses missing or symbolic-link candidates, and deletes only the derived file.

`ConfirmedLiveOrderWorkerTransaction` now receives that store but remains unregistered. After a typed success, it attempts the terminal save exactly as before. Only if that save throws does it request deletion of the result's preview reference with `CancellationToken.None`, preventing caller cancellation from skipping this one compensation. A deletion failure emits only a fixed safe warning and the original terminal persistence exception is rethrown. The stored claim remains `Acquiring`, so another worker delivery does not replay the provider. A successful terminal save performs no deletion; this is not a retention policy.

### Evidence

- The focused filesystem/provider suite passed `60/60`, including removal of exactly one valid opaque preview while preserving a second file and refusal of malformed, absent, and symbolic-link paths.
- Two fresh disposable-PostGIS fault-path tests passed `2/2`: a controlled second `SaveChanges` failure issued one delete request, retained `Acquiring`, and avoided a duplicate provider call; when that delete itself threw, the observed exception remained the controlled terminal persistence failure.
- Required local verification passed: formatter verification; warning-as-error Release build with `0` warnings and `0` errors; Domain `88/88`; ordinary Infrastructure `258` passed with `50` explicit PostGIS/live skips; ordinary Web `131` passed with `19` explicit PostGIS skips; client-script coverage; and `git diff --check`.
- A full shared-database `Category=PostGIS` command remains unsuitable as one aggregate regression because pre-existing reset-heavy test classes collide while creating/resetting the same database. The targeted proof therefore used its own named container. The `darkvessels-preview-compensation` container, network, and volume were removed after verification; existing demo and smoke containers were not changed.

### Observed result

The narrow persistence-failure path cannot leave a successfully stored preview referenced nowhere without first attempting safe deletion. It neither creates a retry loop nor widens the filesystem capability: unsafe references and reparse-point paths are refused, and a cleanup fault cannot overwrite the primary database failure.

### Interpretation and limitation

This is a synthetic controlled fault result, not end-to-end live delivery. It does not prove a real CDSE preview was persisted, that Web can serve live preview bytes, that a cleanup warning reaches a reviewed operational sink, or that every storage failure can be recovered. Successful previews remain intentionally retained; there is no configurable age, sweep job, retention audit event, poison-work quarantine, customer live-order path, production migration, browser evidence, or deployment claim.

### Impact and next action

`DEV-09F-E` resolves the known orphan-preview window while preserving the fixture-first application composition. The next unlocked reliability decision is malformed/poison-work quarantine. Automated retention/expiry remains the separately parked `P1-03`; actual customer live composition still requires an explicit owner-approved scope after those safeguards.

## LOG-2026-11-17-04 — Nullable performance evidence and protected comparison report proven locally

**Phase/task:** Follow-up performance evidence, `P1-02`\
**Specification trace:** `US-08` AC1–AC3; `FR-13`; `QR-03`, `QR-07`, `QR-12`, `QR-14`, `QR-16`\
**Thesis theme:** Measurement validity, explicit uncertainty, ownership-scoped reporting, and schema evolution\
**Environment:** Local `feature/performance-evidence`; .NET SDK `10.0.402`; xUnit; synthetic provider; fresh separately named disposable PostGIS services at `127.0.0.1:55457` and `127.0.0.1:54349` through the existing Colima daemon; no Copernicus call, credential access, Worker/Web live composition, retained test container, demonstration-database access, or deployment action

### Question or hypothesis

Can a completed investigation retain and compare performance information without treating deterministic fixture clock values, missing catalogue statistics, or absent processing measurements as real observations?

### Method or change

`InvestigationPerformanceEvidence` is a one-to-one terminal record with nullable duration, product-count, byte-count, and effective-preview-bound fields. Its null representation has an explicit meaning: unavailable, never zero and never an estimate. A record may be attached only once an investigation is terminal. The fixture worker writes that explicit all-unavailable record for succeeded, no-data, and failed fixture outcomes, so test fixtures prove record shape but do not manufacture timings.

The still-unregistered live terminal processor samples only a monotonic acquisition interval around its controlled provider call. It also records the validated preview byte count on success, the acquiring-to-terminal lifecycle duration when ordered timestamps exist, and the exact configured preview dimensions, byte limit, and acquisition timeout. It does not invent catalogue-query duration, catalogue product count, or processing duration because checkout discovery does not currently persist and link those observations to the eventual order.

The new protected `/performance` report reuses the established Buyer-own/Maritime-Analyst-same-organisation visibility rule. Each completed evidence row shows source mode, collection, AOI envelope, requested date range, effective preview bounds, and each measured field. Missing fields render `Unavailable`. Platform Operators do not receive this customer-record route. A third migration creates the evidence table; its down path refuses to discard retained evidence.

### Evidence

- Domain evidence-shape tests passed `92/92`, including terminal-only attachment, explicit unavailable values, zero-versus-unavailable preservation, observed-value validation, and the all-or-nothing acquisition-bound rule.
- Four focused ordinary provider/fixture-worker tests passed against the new disposable ordinary PostGIS database. They prove that synthetic live persistence retains the observed byte/bound fields while fixture terminal records retain null metrics.
- One focused protected PostGIS HTTP test passed. It proves the owning Buyer and same-organisation Analyst see the live synthetic record with its source/context, `842 ms` acquisition, `3000 ms` lifecycle, `28,668` bytes, and 256×256/2 MiB/90-second bounds; a cross-organisation Buyer receives the safe empty report.
- Seven isolated operational-migration tests passed against the separate migration database. They prove creation of the evidence table, nullable metric persistence, legacy-baseline adoption plus migration, and refusal to down-migrate when evidence would be removed.
- Formatter verification and the warning-as-error Release solution build completed with `0` warnings and `0` errors. The default credential-free regression passed Domain `92/92`, Infrastructure `258` with `51` explicit PostGIS/live skips, Web `131` with `20` explicit PostGIS skips, and client-script coverage. The isolated containers are removed after verification; existing smoke and default test containers were not changed.

### Observed result

The application can retain a clearly typed distinction between measured and unavailable performance values, then display comparable request context without broadening customer visibility. A fixture run now produces a reportable evidence record precisely because every unavailable value remains visibly unavailable. The current live seam preserves the limited observations it actually owns.

### Interpretation and limitation

This is measurement plumbing and controlled local evidence, not a benchmark. The `842 ms` and `3000 ms` values are synthetic test inputs that prove persistence and presentation, not a claim about Copernicus performance. The earlier single authorised catalogue/preview observations remain distinct factual runs. Current checkout discovery still lacks durable catalogue duration/product-count linkage; current processing has no independent timed operation; the live worker is unregistered; and no customer live order, real preview delivery, retention, poison-work quarantine, deployment, or repeated comparable benchmark exists.

### Impact and next action

`P1-02` is complete as a bounded report/evidence slice: it records and reports only values that exist at the current boundaries. The remaining P1 retry, retention, and analyst-review work remains separate. The next unlocked product work cannot infer retention or poison-work policy; those require their documented decision before implementation. Any future live-composition change must keep the unavailable semantics and add collection points for catalogue/product/processing metrics rather than backfilling estimates.

## LOG-2026-11-17-05 — Persisted analyst operational review proven without changing acquisition results

**Phase/task:** P1 follow-up, `P1-04`\
**Specification trace:** `US-13` AC1–AC3; persisted-review portion of `FR-23`; `QR-01`, `QR-07`, `QR-12`, `QR-14`, `QR-16`\
**Thesis theme:** Role-bounded operational verification, immutability, audit retention, and test-first schema evolution\
**Environment:** Local `feature/analyst-review-foundation`; .NET SDK `10.0.402`; xUnit; fixture identities; a fresh separately named disposable PostGIS Compose project at `127.0.0.1:55457` plus migration database at `127.0.0.1:54349` through the existing Colima daemon; no Copernicus call, credential access, live worker composition, demonstration-database access, retained test container, or deployment action

### Question or hypothesis

Can a same-organisation maritime analyst record whether a completed delivery is operationally usable while retaining the original acquisition result and avoiding any scientific or vessel-detection conclusion?

### Method or change

The first domain tests specified that a review is possible only after `Succeeded`, `NoData`, or `Failed`; it must carry a UTC timestamp and one of the two closed statuses `Usable` or `RequiresFollowUp`; and neither a queued order nor a second review can mutate the record. `OperationalReview` is therefore a one-to-one record keyed by `PurchaseOrderId`, separate from `Investigation` and `InvestigationResult`.

The Infrastructure write boundary accepts only an order ID, trusted `RequestingUser`, and closed status. It accepts only the Maritime Analyst role, filters the order to the analyst's organisation, loads its persisted lifecycle, derives reviewer identity and time server-side, and treats invisible/non-terminal records as one unavailable result. A competing/repeated submission cannot overwrite the first review. The customer-facing read boundary materialises the review with an otherwise visible order, so an authorised Buyer or same-organisation Analyst can see its labelled status but not the reviewer identity.

The Analyst-only, antiforgery-protected `/orders/{id}/operational-review` page shows selected-offer provenance, safe lifecycle events, an authorised preview where available, and normalised failure category/message code only when the order failed. Its form offers only `Usable` and `Requires follow-up`, explicitly calls the record an operational usability check, and states that it is not a scientific detection conclusion. A generated fourth migration creates `operational_reviews`; its down path refuses to remove the table if a review exists.

### Evidence

- Domain tests passed `96/96`, including terminal-only creation, UTC/closed-status validation, single-record immutability, and preservation of the terminal acquisition state.
- Protected default Web contracts passed `9/9` for the review/order-detail surface: Analyst-only entry, trusted identity forwarding, antiforgery validation, safe status visibility, and reviewer-identity non-disclosure. The complete default Web regression passed `137` with `21` explicit PostGIS skips.
- Three focused disposable-PostGIS service tests passed: same-organisation record persistence, role/organisation/lifecycle rejection with no review, and repeated-submission non-overwrite.
- One protected disposable-PostGIS HTTP test passed: an Analyst recorded `Usable`, the original fixture result remained unchanged, the owner saw the status but no analyst identity, and the owner's direct review route was denied.
- Eight isolated operational-migration tests passed. They include latest-schema migration/adoption coverage and the new refusal to down-migrate when an `operational_reviews` row would be discarded. The ordinary Infrastructure regression passed `259` with `55` explicit PostGIS/live skips; the client coverage suite and formatter verification passed.

### Observed result

The platform now stores a narrow, auditable operational delivery check without allowing it to rewrite source provenance, preview metadata, lifecycle state, or the result's non-detection claim. The reviewer, time, and closed status exist durably; authorised users receive only the status needed to understand the organisation's usability check.

### Interpretation and limitation

This is a local fixture and synthetic persistence proof, not a scientific review, a vessel-detection result, a multi-review workflow, or an organisational approval process. There is intentionally no free-text note, amendment/history capability, cross-organisation review, reviewer-identity display, notification, operator browse route, browser usability study, live customer order, or deployment claim. The review's `Usable` status means the delivery can be checked operationally; it does not validate imagery quality for research or detect any vessel.

### Impact and next action

`P1-04` is complete as the smallest persisted analyst-review slice. The remaining P1 retry and temporary-retention work still lack the required configured policy decisions (retry kinds/count/schedule, and retained-file age/store/cleanup contract) and remain parked rather than inferred. `P2-01` remains gated on completion of all P1 work and unambiguous labelling.

## LOG-2026-11-17-06 — Safe lifecycle measurements implemented without fixture timing claims

**Phase/task:** Phase 2 operations follow-up, `DEV-08D`\
**Specification trace:** `US-09`; `QR-10`; `FR-13` evidence support; `AT-OPS-04`\
**Thesis theme:** Measurement validity, observable queueing, uncertainty, and migration safety\
**Environment:** Local `feature/operational-lifecycle-measures`; .NET SDK `10.0.402`; xUnit; deterministic fixture and synthetic live-provider seams; no Copernicus call, credential access, live Worker/Web composition, customer live order, deployment, or retained container

### Question or hypothesis

Can the existing terminal evidence model record observable queue age and current retry behaviour without converting fixture clocks, missing event history, or an absent retry policy into claimed measurements?

### Method or change

`Investigation` now derives queue age only when its persisted event collection contains sequence `0` in `Queued` state and a later `Acquiring` timestamp. If either point is absent or chronologically inconsistent, it returns no value. The live terminal-outcome processor carries that nullable value into its existing evidence record and explicitly records retry count `0`: it performs no automatic retry. The already captured monotonic acquisition duration remains the provider-duration measure where available.

Fixture processing is intentionally unchanged: its terminal evidence remains all-unavailable, so a deterministic test clock is never presented as performance evidence. The protected `/performance` report adds queue age and automatic-retry fields while retaining `Unavailable` semantics and the existing Buyer-own/Analyst-same-organisation boundary. A new nullable-column migration protects previously recorded queue/retry values from a destructive downgrade.

### Evidence

- Domain tests passed `98/98`, including positive queue-age derivation, missing-history unavailability, and rejection of negative queue/retry values.
- The warning-as-error Release solution build passed with `0` warnings and `0` errors. Default Infrastructure regression passed `259` with `56` intentional PostGIS/live skips; default Web regression passed `137` with `21` intentional PostGIS skips.
- The synthetic live-outcome component test asserts one-second queue age and zero automatic retries. The protected PostGIS report contract and nine migration tests are included for the explicit real-database profile.
- The local Docker Desktop daemon became unresponsive while starting the uniquely named disposable profile; the real-PostGIS run therefore failed before test setup with connection refusal on `54349`. This was an environment limitation, not a product assertion failure. The disposable profile did not start, and no existing container was changed.
- Hosted PR `#50` supplied the independent clean-run confirmation: Verify passed in `3m24s`, Containerize in `1m30s`, Analyze in `3m03s`, and the SonarCloud quality gate passed. Verify runs the full formatter, default suites, and fresh disposable Infrastructure/Web PostGIS categories, so it covered the nine guarded migration tests and protected performance-report contract that the local daemon could not run.

### Observed result

The code path now distinguishes an observed live queue interval and a known no-retry count from unavailable values. It does not turn the fixture path into a performance source, and it prevents a downgrade from silently discarding either new measurement when recorded.

### Interpretation and limitation

This is component, default-suite, and clean hosted integration evidence, not a benchmark, deployed telemetry result, live-provider measurement, queue-scheduling system, or retry policy. The current `0` means that the implemented worker made no automatic retry; it does not specify what failures should later be retryable, how many retries are allowed, or their schedule.

### Impact and next action

`DEV-08D` closes the bounded code, documentation, and clean hosted verification part of the QR-10 measurement gap while preserving unavailable semantics. `P1-01` retry scheduling and `P1-03` retention still require their explicit policy decisions and remain parked.

## LOG-2026-11-17-07 — Quality-gate refactor of lifecycle-evidence construction

**Phase/task:** Continuous thesis evidence, `THS-02`; quality follow-up to `DEV-08D`\
**Specification trace:** `QR-01`, `QR-07`, `QR-10`, `QR-16`; `AT-OPS-04`\
**Thesis theme:** Small-batch delivery, static analysis as feedback, and preservation of measurement semantics\
**Environment:** Local `feature/performance-evidence-input-model`; .NET SDK `10.0.402`; default test profiles; hosted GitHub Actions and SonarQube Cloud; no Copernicus call, Docker daemon use, credential access, live Worker/Web composition, deployment, or retained test container

### Question or hypothesis

Can a quality finding about a cumbersome twelve-argument construction API be removed without changing the nullable measurement model, its validation behaviour, or the established unavailable-versus-zero distinction?

### Method or change

The lifecycle-evidence feature was first merged only after its required checks passed. The subsequent static analysis identified a maintainability concern in the internal construction path: a private constructor and public factory accepted twelve optional measurements. Rather than suppressing the finding, the follow-up uses a named `InvestigationPerformanceEvidenceInput` object. Production code and test fixtures now state each measurement by property name, so a reader can see which observations exist and which are deliberately omitted.

Validation remains inside the evidence aggregate. Caller-expression support retains the lower-camel-case parameter names used by existing validation failures without passing manual name strings into the helper methods. The refactor did not change persistence columns, migration history, report output, queue-age derivation, the explicit zero-retry value, or fixture rows' all-unavailable representation.

### Evidence

- The warning-as-error Release solution build passed with `0` warnings and `0` errors.
- Default local regression passed: Domain `98/98`; Infrastructure `259` passed with `56` explicit PostGIS/live skips; Web `137` passed with `21` explicit PostGIS skips.
- PR `#51` passed all required hosted gates before merge: Verify in `3m31s`, Containerize in `1m41s`, Analyze in `4m07s`, and the SonarCloud analysis in `39s`. Hosted Verify includes formatting, the migration snapshot, and fresh disposable PostGIS Infrastructure/Web categories.
- The branch was merged to `develop` as `f6de23e` and deleted both remotely and locally under the normal feature-branch routine.

### Observed result

The evidence record is now assembled through explicit named fields while retaining the same validation and nullable semantics. The delivery history also shows that static analysis can initiate a small corrective slice after functional work has already passed, rather than being treated only as a release veto.

### Interpretation and limitation

This is an API-readability and maintainability refactor, not new operational functionality. It does not produce a new performance measurement, retry policy, retention rule, browser result, live-provider result, or deployment observation. The passed hosted checks demonstrate the existing test and quality gates for this change; they do not remove the documented need for owner-approved policy and deployment work.

### Impact and next action

The lifecycle-evidence implementation and its construction API are now both cleanly verified. The remaining product work stays deliberately parked: retry behaviour needs retryable-failure, attempt-count, and schedule decisions; retention needs a duration, storage scope, cleanup/audit semantics; `DEV-10` and Hetzner work remain owner-present.

## LOG-2026-11-17-08 — Bounded transient retry scheduling implemented without live composition

**Phase/task:** Follow-up reliability, `P1-01`\
**Specification trace:** `US-06` AC1–AC3; `FR-11`; `FR-12`; `QR-09`; `QR-10`; `AT-RETRY-01`\
**Thesis theme:** Explicit failure policy, durable scheduling, idempotency, and safe operational evidence\
**Environment:** Local `feature/bounded-live-retry-policy`; .NET SDK `10.0.402`; deterministic clocks; closed synthetic provider outcomes; no Copernicus request, credential access, Web/Worker composition, customer live order, retained container, or deployment action

### Question or hypothesis

Can a temporary provider outage be retried without creating an implicit replay loop, exposing diagnostics, or allowing an early or duplicate provider call?

### Method or change

The policy is deliberately small and explicit. Only `ProviderUnavailable`, `RequestTimedOut`, and `RateLimited` may be retried. It permits at most two retries, with a 30-second first delay and a 60-second second delay. Rejected requests, authentication/configuration failures, malformed responses, and any exhausted transient failure use the existing terminal safe-failure path.

When a retry is scheduled, the domain aggregate returns from `Acquiring` to `Queued` and persists a safe category/code, `RetryCount`, and `NextAttemptAtUtc`; it does not fabricate a terminal event, result, or performance record. The confirmed-live claim adds the same due-time condition to its PostgreSQL selection and the domain transition independently refuses a premature start. The original acquisition timestamp remains the lifecycle start, so a later terminal outcome can preserve the total observed queue interval and durable retry count. The retry columns and claim index have a dedicated migration whose downgrade refuses to discard recorded retry state.

### Evidence

- The warning-as-error Release solution build passed with `0` warnings and `0` errors, and EF reported no pending model changes after the generated migration.
- Domain regression passed `99/99`. The added deterministic transition test covers safe scheduling, first-attempt timestamp preservation, premature-claim refusal, retry claim cleanup, and lifecycle events.
- Default Infrastructure regression passed `269` with `58` explicit PostGIS/live skips. The focused policy and terminal-processor cases are part of that run and cover the transient allow-list, 30/60-second backoff, safe configuration bounds, scheduled category/code, and terminal non-retry behaviour.
- The unaffected protected Web regression passed `137` with `21` explicit PostGIS skips.
- The controlled PostgreSQL worker sequence and guarded down-migration test are included in the explicit PostGIS profile. The local Docker daemon was unavailable, so they were skipped rather than treated as a product failure; no existing container was changed. Hosted CI remains the required independent execution of those cases.

### Observed result

The controlled seam now has a durable, bounded retry schedule rather than an inferred retry counter. It cannot retry an allow-listed failure more than twice, cannot claim it before its due UTC instant, and sends every excluded or exhausted outcome through the established terminal safe-diagnostic path. Repeated delivery after a terminal outcome remains a no-op.

### Interpretation and limitation

This is deterministic domain/component/default-suite evidence, not a real provider outage, hosted queue service, customer-order retry, or deployment result. The policy is constructor-injected into the unregistered confirmed-live transaction; it is not a new default Worker configuration and does not supply poison-work quarantine, operator intervention, preview retention, or live-preview delivery. The safe category/code remains an operational classification, not raw provider diagnostic content.

### Impact and next action

`P1-01` closed through PR `#53`: Verify, Containerize, Sonar analysis, the published quality gate, and CodeRabbit were green before merge to `develop`. The separate `P1-03` work then remained to distinguish temporary staging artefacts from retained successful previews, record cleanup outcomes safely, and preserve result metadata when cleanup fails. `DEV-10` and Hetzner remain owner-present work.

## LOG-2026-11-17-09 — Private preview staging retention proven without application composition

**Phase/task:** Follow-up reliability, `P1-03`\
**Specification trace:** `US-10` AC1–AC3; `FR-17`; `QR-09`; `QR-10`; `AT-RET-01`\
**Thesis theme:** Bounded cleanup, safe operational audit, and preservation of acquisition evidence\
**Environment:** Local `feature/preview-staging-retention`; .NET SDK `10.0.402`; deterministic clock/policy tests; local filesystem test root; no Copernicus request, credentials, application composition, customer live-preview route, retained test container, demo-database access, or deployment action

### Question or hypothesis

Can the system clean up only stale private preview staging artefacts while preserving published preview files, successful result metadata, and a safe auditable outcome when cleanup cannot access storage?

### Method or change

The retention contract is deliberately narrower than preview expiry. `FileSystemProviderPreviewStore` owns a private staging convention and considers only an exact `.preview-{32-lowercase-hex}.tmp` filename below its private root. The injected policy fixes a 24-hour maximum age and one-hour recurrence. Final opaque `{64-hex}.png` previews, unknown files, directories, and reparse points are not candidates.

`PreviewTemporaryFileRetentionCycle` asks the store to sweep one cutoff and stores an independent `PreviewTemporaryFileCleanupAudit`: UTC time, cutoff, aggregate eligible/deleted/failed counts, and either `completed` or `cleanup_failed`. It contains no path, opaque reference, raw exception text, or link to an investigation. I/O or access faults are caught as a fixed `cleanup_failed` audit and do not modify a succeeded investigation or its result. The migration refuses to drop recorded audits on downgrade. The one-hour `PreviewTemporaryFileRetentionWorker` type remains unregistered, as do the filesystem store and cycle.

### Evidence

- `dotnet format DarkVessels.sln --verify-no-changes --no-restore --verbosity minimal` completed without changes.
- The warning-as-error Release solution build passed with `0` warnings and `0` errors. EF Core reported no pending model changes after the generated audit migration.
- Domain regression passed `99/99`; Infrastructure regression passed `277` with `61` explicit PostGIS/live skips; and Web regression passed `137` with `21` explicit PostGIS skips.
- Focused filesystem/policy/worker tests exercise exact stale-name deletion, preservation of final/unknown/new entries, reparse-point refusal, configured 24-hour/one-hour bounds, and recurring-worker scheduling. The controlled PostGIS profile includes successful-audit, failed-audit/result-preservation, and downgrade-guard cases.
- The local Docker daemon was unavailable, so PostgreSQL-tagged cases were skipped rather than treated as a product failure. No existing container was changed; the hosted pull-request gate remains the independent execution of those cases.

### Observed result

The sweep can affect only the private temporary naming contract. A finished preview and its existing result are outside the cleanup set. Each attempted sweep creates one durable, path-free aggregate audit; an infrastructure cleanup fault records `cleanup_failed` without exposing diagnostics or changing the completed acquisition.

### Interpretation and limitation

This is local component/default-suite evidence for a future composition seam, not proof that a scheduled production job runs, that a customer can obtain a live preview, or that final previews expire. It neither composes a provider nor implements poison-work quarantine, result expiry, customer live-order forwarding, a real provider call, browser acceptance, deployment, or recovery operations.

### Impact and next action

`P1-03` completes the final bounded P1 reliability slice. All P1 items are now complete as unregistered, explicitly limited seams. `P2-01` remains parked until all P0 as well as P1 work is complete and its fixture-AIS labelling can remain unambiguous; `DEV-10` browser evidence and Hetzner deployment remain owner-present work.

## LOG-2026-11-18-01 — Bounded P0 operations slice reconciled as complete

**Phase/task:** P0 operations, `DEV-08` completion reconciliation\
**Specification trace:** `US-09` AC1–AC3; `FR-14` to `FR-16`; `QR-01`; `QR-06`; `QR-10`; `QR-14`; `AT-OPS-01..04`\
**Thesis theme:** Safe observability, evidence-led completion, and explicit operational limits\
**Environment:** Existing local and hosted evidence only; no new provider request, credential access, customer-flow change, deployment action, or production configuration

### Question or hypothesis

Do the already merged operations slices collectively satisfy the bounded P0 operational requirement without silently turning local fixture/controlled evidence into a deployment or live-provider claim?

### Method or change

The task record and traceability were reconciled against its four acceptance scenarios. `DEV-08A` supplies the operator-only correlated lifecycle projection; `DEV-08B` proves closed safe-diagnostic mapping and redaction-by-dropping; `DEV-08C` supplies the Worker heartbeat and separate liveness/readiness boundary; and `DEV-08D` supplies observed-or-unavailable lifecycle evidence with guarded persistence. No production code or runtime configuration was changed in this reconciliation.

### Evidence

- `LOG-2026-11-11-16`, `LOG-2026-11-11-17`, and `LOG-2026-11-11-18` record the first three slices' local, disposable-PostGIS, protected HTTP, and hosted-gate evidence.
- `LOG-2026-11-17-06` records `AT-OPS-04`, including the warning-free build, default regression suites, guarded migration, and PR `#50`'s clean hosted disposable-PostGIS verification after the local Docker outage.
- The acceptance catalogue and traceability map `AT-OPS-01..04` to `US-09`, `FR-14..16`, and the relevant quality requirements. The task is complete at that bounded level; its remaining exclusions are explicitly retained.

### Observed result

An operator can receive only a redacted, correlated lifecycle view; known synthetic sensitive values cannot pass the controlled diagnostic boundary; health separates the Web process from database/worker readiness; and lifecycle timing remains measured or unavailable rather than invented. Every stated P0 operations acceptance slice has evidence.

### Interpretation and limitation

This completion is not a claim of a real-provider health probe, multi-worker runtime, hosted observability sink, browser study, production configuration, or deployment. Those are separate future scope and cannot be inferred from the completed local/hosted test evidence.

### Impact and next action

`DEV-08` is now **Done (bounded P0 operations slice)**. `DEV-09` remains in progress because application live-order forwarding, actual live-preview delivery, poison-work policy, and production/deployment evidence remain intentionally incomplete. The reviewed planned-downtime adoption runner is already available through the Migrator; it does not make a production upgrade claim. `DEV-10`, `DEV-11`, `CI-01`, and `P2-01` retain their documented dependencies or owner decisions.


## LOG-2026-12-17-01 — Architecture and HTTP contracts reviewed

**Phase/tasks:** `QA-ARCH-01`, `QA-API-01`, `QA-CDSE-01`, `QA-AGENT-01`, `QA-MUT-01`\
**Specification trace:** `US-09` / `FR-16` / `AT-OPS-03`; `US-04` / `FR-21`; `QR-07` evidence discipline\
**Environment:** Local isolated review from integrated `develop` at `99664cc`; .NET SDK `10.0.402`

### Method and observed evidence

- The specification, technical plan and task updates preceded the contracts in local commits `4d6d3eb` and `514b0a5`. The [as-is graph](../architecture/as-is-dependency-graph.md) was checked against eight project files: 13 exact direct references and no cycles. Compose relationships were cross-checked against source, not run.
- Before adding the [inbound operational OpenAPI JSON](../../specs/contracts/operational-health.openapi.json), four compiled contract tests failed on the missing artifact. After adding it, the four contract tests and the existing fixture health endpoint test passed. The new tests use in-process HTTP and deterministic health-check replacements; they cover anonymous liveness/200, healthy readiness/200, degraded-worker readiness/503 and unhealthy-dependency readiness/503 without a real database.
- The separate [Copernicus OpenAPI YAML](../../specs/contracts/copernicus-sentinel-hub.openapi.yaml) is a client-side projection for the unregistered adapter, not an inbound API or new provider activation. Static verification checked parsing, the three POST operations, server and OAuth token URL, media types, and all eight local references. The artifact records its official vendor references; it was not validated by a full OpenAPI meta-schema validator.
- Added [repository agent guidance](../../AGENTS.md), adapted from the [prior Vejle procurement guide](https://github.com/mitanuriel/anskaffelsesplatform/blob/main/AGENTS.md) and verified against this repository’s commands and gates. [Mutation-testing feasibility](../testing/mutation-testing-feasibility.md) was a proposal at this checkpoint. The [subsequent pilot](#qa-mut-01) records execution separately.
- Restored the solution using only the existing NuGet cache with audit disabled for that offline restore. `dotnet format DarkVessels.sln --verify-no-changes --no-restore` and `dotnet build DarkVessels.sln -c Release --no-restore --warnaserror` passed (zero build warnings/errors). The Release solution suite filtered with `Category!=PostGIS&Category!=LiveCopernicus&Category!=LiveCopernicusPreview` passed 517 tests (99 Domain, 277 Infrastructure, 141 Web), with no failures or skips among selected tests.

### Limits

Parallel AI agents drafted the artifacts; the integration review checked project references, contract structure and observed .NET test results against the actual source. No provider, Docker/PostGIS, hosted CI/Sonar, deployment, full OpenAPI validator, or visual Mermaid renderer was used; no runtime source changed.

## LOG-2026-12-17-02

**QA-AGENT-01 — Feature and release permissions (QR-07, QR-16)**

The isolated `feature/architecture-qa-review` worktree started clean at `0e85daa` (`git status --short --branch`, `git rev-parse HEAD`). Reviewed [agent instructions](../../AGENTS.md) against [delivery steps 7–10](../requirements/delivery-routine.md). Agents may merge verified feature PRs into `develop`. Only the repository owner may open and merge the release PR into `main`.

Reviewed the changes with `git diff -U0`. `git diff --check` passed. A Python check verified 20 local references in the guide, routine, task row and log entry, including the new logbook anchor.

Documentation only. No product tests, hosted CI or Sonar checks ran. No push, PR or merge occurred.

### QA-AGENT-01 follow-up — Feature PR review

The repository owner delegated routine feature PR validation and review to agents. Existing scope approvals, required hosted checks and the repository owner’s exclusive release role remain in force.

After [run #145](https://github.com/mitanuriel/DarkVessels/actions/runs/50111958564) failed on Identity advisories, [PR #62](https://github.com/mitanuriel/DarkVessels/pull/62) passed [CI #146](https://github.com/mitanuriel/DarkVessels/actions/runs/50113789121) and the Sonar quality gate and merged into `develop` at `127ad90`. The combined source snapshot passed forced audited restore, transitive vulnerability scan, format verification, strict Release build, EF snapshot, 58 targeted authentication/health tests and all 517 default tests. The hosted PostGIS results for #62 apply to that patch only.

## QA-MUT-01

17 December 2026 · [Diagnostic criteria and command](../testing/test-strategy.md#qa-mut-01) · integrated base `99664cc`, specification `e0934a8`, runner and test `b641a4e`. No production changes. Ran `python3 scripts/date-range-mutation.py` on macOS, SDK 10.0.402, Stryker.NET 5.0.0, VSTest Release, concurrency 1, 600 s per invocation. Two early launches from synced Documents failed (4.6 s process termination and 58.7 s assembly load failure, compiler DLL marked dataless). No scores for either. Installing the same pinned tool in the local cache resolved startup.

| Local report directory under artifacts/date-range | Domain baseline | Mutation wall time | Killed | Survived | Ignored | NoCoverage / Timeout / CompileError / other |
| --- | --- | --- | --- | --- | --- | --- |
| run-tm1hdgyj/reports (original tests at e0934a8, working runner) | 99 passed | 21.4 s | 17 | 3 | 5 | 0 / 0 / 0 / 0 |
| run-si9x3coj/reports (b641a4e contents) | 100 passed | 17.8 s | 18 | 2 | 5 | 0 / 0 / 0 / 0 |

Both baselines had zero failures and skips. Verified local `mutation-report.html` and `mutation-report.json`. Both JSON reports have 14 source entries, 13 empty mutant lists and 25 entries only for `src/DarkVessels.Domain/Selections/DateRange.cs`, matching the original text. The 5 ignored entries are redundant blocks. **Generation limitation:** both CLI logs count 692 initial candidates across Domain, including 39 compile errors, 628 exclusions by file filter and 5 ignored blocks, leaving 20 tested. Only testing and nonempty report entries were file-scoped. The diagnostic detected 17/20 then 18/20. These observations cannot establish strictly one-file candidate generation or wider acceptance coverage.

- Line 19, mutant 562 changed `end < start` to `end <= start`. A single day is within the 31 inclusive days in US-11 AC1 and is not reversed under AT-SEL-02. The original tests missed this. Added only `TryCreate_WhenStartAndEndAreTheSameDay_AcceptsOneInclusiveDay`. It passed normally and was the sole test named in the rerun’s `killedBy` for 562.
- Line 17, mutant 560 removed the null guard. A null limit violates the non-null caller contract. No specified null-exception behaviour was found. Line 50, mutant 581 emptied the configuration exception message. The tests already require rejection and the wording is unspecified. Both survived again. Neither warrants a product change or a wording assertion.

Passed `dotnet format tests/DarkVessels.Domain.Tests --no-restore --verify-no-changes` and `dotnet build tests/DarkVessels.Domain.Tests -c Release --no-restore --warnaserror` (0 warnings/errors). Kept checks local to the affected projects. Full solution, database, providers, CI and deployment were not run.

### Integration verification on develop base eb36357

On 17 December 2026, tested an exported Git snapshot of `210fd99` outside synced Documents. The runner now enables NuGet auditing. Repeated the post-test pilot only with SDK 10.0.402 and Stryker.NET 5.0.0 under the same one-worker, 600-second limit. The original before/after measurements above remain historical.

```sh
python3 scripts/date-range-mutation.py
dotnet restore DarkVessels.sln --force -p:NuGetAudit=true -p:NuGetAuditMode=all -warnaserror --configfile artifacts/date-range/NuGet.Config
dotnet format DarkVessels.sln --verify-no-changes --no-restore
dotnet build DarkVessels.sln -c Release --no-restore --warnaserror -m:1
dotnet test DarkVessels.sln -c Release --no-build --no-restore --filter 'Category!=PostGIS&Category!=LiveCopernicus&Category!=LiveCopernicusPreview' -m:1
```

The baseline passed 100 tests. In 24.0 seconds, the pilot reproduced 18 killed, 2 survived (560 and 581), 5 ignored and zero other reported statuses. Only DateRange.cs had mutants in the 14 JSON source entries. The single-day test alone killed 562. Verified HTML and JSON in `artifacts/date-range/run-_85kcqbt/reports/` within the local snapshot. The same 692 candidates, 39 compile errors, 628 file exclusions and 5 ignored blocks left 20 tested. The observed 18/20 applies only to those mutants.

Audited restore and formatting passed. The strict build had zero warnings and errors. All 518 selected tests passed (100 Domain, 277 Infrastructure, 141 Web), with zero failed or skipped. No local Docker, PostGIS, live-provider or deployment checks ran. Hosted checks are tracked separately on the PR.

### Python runner coverage

[PR #63](https://github.com/mitanuriel/DarkVessels/pull/63) at `a480294` passed CI and scanner execution but failed the Sonar gate at 0% new-code coverage against 80% required. The workflow collected .NET and JavaScript coverage only. At `55f2745`, added offline tests for tool selection, baseline failure, process isolation, timeout, report scope, stale or missing evidence and status counting. A missing report originally raised an unpacking error. It now exits with an explicit no-score message.

With Python 3.13.1 and coverage.py 7.13.4, `python -B -m coverage run --branch -m unittest discover -s tests/python -v` passed 10 tests. `python -m coverage xml -o TestResults/python/coverage.xml` reported 64/65 statements and 11/12 branches covered for the runner. The [Sonar workflow](../../.github/workflows/sonarqube-cloud.yml) imports this format without any mutation job, coverage exclusion or threshold change.

Separately, `python3 scripts/date-range-mutation.py` on a local export of `55f2745` passed 100 Domain tests with SDK 10.0.402. Stryker 5.0.0 took 17.4 seconds with one worker and the 600-second limit. Both reports in `artifacts/date-range/run-lkj8s1da/reports/` passed validation. Only DateRange.cs had reported mutants (18 killed, 2 survived, 5 ignored, zero other statuses). The same project-wide generation limitation applies. The earlier full solution results belong to `210fd99`. No local Docker or live provider was used.

## DOC-02

On 17 December 2026, move the six specifications listed in the [specification map](../../specs/README.md) from the documentation tree on `develop` at `eb36357`. Keep traceability, technical decisions, test strategy and historical evidence in place. Only the Web test project reads the health JSON from its source path. Its output path stays unchanged.

- Compare each move with the baseline using Git and Python, allowing only relative link updates. Both OpenAPI files matched byte for byte. The Markdown relative link and anchor scan and stale path search passed. The plan's pre-existing absolute historic thesis link is outside the repository and did not resolve locally.
- With SDK 10.0.402 and two logical processors, restore from the local cache only (`dotnet restore DarkVessels.sln --source "$HOME/.nuget/packages" --disable-parallel -p:NuGetAudit=false -m:1`). No advisory scan ran. `dotnet build DarkVessels.sln -c Release --no-restore --warnaserror -m:1` passed with zero warnings and errors. `dotnet format DarkVessels.sln --verify-no-changes --no-restore` passed.
- `dotnet test tests/DarkVessels.Web.IntegrationTests -c Release --no-build --no-restore --filter FullyQualifiedName~OperationalHealthContractTests` passed all four cases with no skips. `cmp` confirmed the copied JSON matched the source.
- The full suite, Docker, PostGIS, live providers, hosted CI and Sonar were outside this local check.

## DOC-03

After integrating PR #63 at `8fbe134`, keep the existing [platform specification](../../specs/active/specs.md), [plan](../../specs/active/plan.md) and [tasks](../../specs/active/tasks.md) together. Keep future significant work in the [change index](../../specs/changes/README.md). No feature specifications were backfilled. The DateRange pilot retains its original instructions, generation limits and evidence.

Compared all eight moves with Git and Python, allowing only path changes and the DOC-02 and DOC-03 task entries. Relative links, heading anchors and stale paths passed inspection. The historic thesis reference remains external. Both OpenAPI files matched the baseline byte for byte.

Some previous build outputs were cloud placeholders. Verified a fresh local export of the staged tree with the same cache-only restore, strict Release build, format, health test and file comparison commands as DOC-02. Zero build warnings or errors, 4/4 health cases passed and the output contract matched. `python3 -B -m unittest discover -s tests/python -q` passed 10/10 offline runner tests. No local mutation run, full suite, advisory scan, Docker, PostGIS or live-provider check. Hosted checks are tracked on the PR.

## DOC-04

Expanded the [constitution](../../specs/constitution.md) after the layout merge at `e4d4d6c`. Task checkpoint `bcaea1f` recorded the scope before editing. Reviewed the seven principles against the delivery routine, agent guide, test strategy and CI profile.

`git diff --check e4d4d6c` passed. A local `python3 -B` check resolved all 15 constitution links relative to the file, compared the creation-date convention with the change index and checked the P0 acceptance rule against QR-01. The checkout example matches US-11, FR-03, FR-04 and AT-CHK-02. The diff covers only the constitution, backlog and this log. No local build, runtime tests or live checks ran for this documentation change. Hosted results belong to the PR.

### DOC-04 follow-up

Refined the draft at `3b845e0` using the [reference constitution](https://github.com/mitanuriel/anskaffelsesplatform/blob/d53823acb4ec15e0397458cfadbb7a6ecb65be1a/specs/constitution.md) for structure. AI assistance proposed the wording. Checked the persisted order and investigation counts against AT-CHK-02 and the direct record request and disclosure limits against AT-AUTH-03. Reviewed QR-01, deterministic fixtures, simulated marker labels and the agent and owner responsibilities against the approved DarkVessels sources.

A local `python3 -B` check resolved all 20 constitution links and checked 511 relative links including 95 anchors across the repository. It compared both examples with the catalogue traces and verified the numbering and creation-date convention. `git diff --check origin/develop` passed. Only documentation changed. No local runtime tests, Docker or live checks ran.

## DOC-05

AI assistance proposed seven task routes. Kept product scope in the specifications and linked the routes to implementation, focused tests and evidence. Reviewed fixture wiring in Web and Worker against the optional Copernicus route and checked the order list against its visibility query and tests.

At `38ee60d` against `17b4d39`, a local `python3 -B` check compared 83 links in the map, README and agent guide with `git ls-tree` and matched eight story IDs and ten explicit acceptance IDs to specification headings. Both pointers resolved. `git diff --check origin/develop HEAD` passed. The map and pointers matched `afdb8b9`. No local runtime, browser or live checks ran for this documentation change. Hosted checks are recorded on the PR.

## CI-01A Unused assignments

On `eb36357` (QR-16, SDK 10.0.402), the existing format and Release build commands both passed a temporary Domain method that assigned `int value = input;`, immediately overwrote it with `value = 42;` and returned it. With only IDE0059 set to warning, the same format command exited 2 with IDE0059 at `LintProbe.cs(7,13)` and no other findings. The probe was removed before clean verification.

```sh
dotnet restore DarkVessels.sln --source "$HOME/.nuget/packages"
dotnet format DarkVessels.sln --verify-no-changes --no-restore
dotnet build DarkVessels.sln --configuration Release --no-restore --warnaserror
dotnet test DarkVessels.sln -c Release --no-build --no-restore --filter 'Category!=PostGIS&Category!=LiveCopernicus&Category!=LiveCopernicusPreview' -m:1
```

Clean formatting passed. The first clean build lost MSBuild workers (MSB4166). A retry with `-m:1 --disable-build-servers` passed, followed by 99 Domain, 277 Infrastructure and 141 Web fixture tests passing. The standard build then passed with zero warnings and errors. The local package cache supplied all eight projects. Hosted CI, Sonar, package audit, Docker, PostGIS and live checks were not run.

After integrating `17b4d39`, the same cache-only restore, formatter and filtered tests passed. The Release build with `-m:1 --disable-build-servers` and warnings as errors passed with zero warnings. All 518 fixture tests passed (100 Domain, 277 Infrastructure, 141 Web). `python3 -B -m unittest discover -s tests/python` passed all 10 runner tests. The negative probe above was on the earlier base. No local package audit, container, PostGIS, live or hosted result is inferred from these checks.

After integrating the documentation changes in `97be70b`, the same formatter, strict Release build (zero warnings and errors), 518 fixture tests and 10 Python tests passed again.

## CI-01 Dockerfile lint

On 17 December 2026, checked both tracked Dockerfiles at `17b4d39` for QR-16. Verified the macOS ARM64 and Linux x86_64 downloads against the [Hadolint 2.16.1 checksums](https://github.com/hadolint/hadolint/releases/download/v2.16.1/checksums.sha256). Used the native binary in a temporary directory.

- `hadolint Dockerfile docker/postgis/Dockerfile` exited 1 at the default threshold. DL3059 flagged three consecutive build steps (separate restores and directory creation). DL3066 flagged the .NET base image's `$APP_UID` and the PostGIS image's named `postgres` account. Neither finding indicated a root user or justified changing build layers or image identities. Keep all five messages visible.
- `hadolint --failure-threshold warning Dockerfile docker/postgis/Dockerfile` exited 0. Appending `USER root` to a temporary copy of the second file and substituting it in the same command produced DL3002 and exit 1.
- Ruby YAML comparison confirmed the existing workflow was unchanged apart from the new job. `bash -n` passed. The extracted script verified the Linux download with `sha256sum -c -` and ran the native executable from a separate runner temp path. Local .NET, Docker, hosted and live checks were outside this local preflight. Check the PR for hosted results.
- On PR #68 at `f1841f5`, Hadolint, Verify, Containerize and Analyze passed. The [quality gate](https://github.com/mitanuriel/DarkVessels/runs/154578008182) failed on unrestricted curl redirects. Restricted both the initial request and redirects to HTTPS and retained checksum verification.
- At `1c8f7d6`, [all three CI jobs](https://github.com/mitanuriel/DarkVessels/actions/runs/50131264242), [Analyze](https://github.com/mitanuriel/DarkVessels/actions/runs/50131264170) and the published SonarCloud gate passed. PR #67 then changed the base, requiring fresh checks.

## CI-01 Push filters

On 17 December 2026 at `0df46dd` (QR-16), a local `ruby -ryaml` check parsed both workflows and compared their [event filters](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax) against five cases. Initially only the ordinary CI push to `develop` failed the expectation. After removing that branch from the push filter, both workflows matched PRs targeting either branch, pushes to `main` and manual dispatch. Only Sonar matched pushes to `develop`.

A `python3 -B` byte comparison against `git show origin/develop:<path>` confirmed that the single push filter was the entire workflow change. Sonar and all jobs were unchanged. `git diff --check origin/develop` passed. These checks model trigger selection locally. No local application, container or live tests ran. See the PR for hosted results.

## SON-02

17 December 2026, develop ada9060, SDK 10.0.402 with DOTNET_PROCESSOR_COUNT=2. [Inventory and decisions](../testing/sonar-triage.md). The serializer, health and parser filter passed 15 cases before and after c5abf4a. New XY boundary and Z cases characterised existing behaviour. No functional red or product defect was observed. The client test added explicit singular and plural checks before simplifying the string. The Web factory exercises fixture seeding.

Passed locally with the AGENTS.md solution commands, serial build and tests (-m:1), restore --disable-parallel -p:NuGetAudit=true -p:NuGetAuditMode=all --warnaserror, Release build --warnaserror (zero warnings), default tests (100 Domain, 277 Infrastructure, 144 Web, zero skipped), dotnet format --verify-no-changes --no-restore and npm run test:client before and after client edits. Existing Node dependencies sufficed. No changes to spatial input validation, persistence or database queries. PostGIS and containers left to hosted verification. Live and deployment checks not run. Consult the feature PR for exact hosted results.

PR #71 at 27d8808 passed Verify, Hadolint, Containerize, Analyze and the SonarCloud gate. The PR analysis still reported one low maintainability suggestion to make LoadUsers static. Store its reusable options on the existing singleton catalog to retain the injected instance API and scope the cache to the host. The strict local Release rebuild passed. Recheck the new head separately.

## UX-05

17 December 2026. Compare develop 900477e with 23ba252 against AT-UX-01, AT-UX-03, AT-UX-04 and AT-MAP-02. The five HTML findings came from [SON-02](../testing/sonar-triage.md). The rule suggested native elements. Browser checks established which differences mattered in use.

| Baseline finding | Observation and decision |
| --- | --- |
| Home region and selection region (2) | Chrome already exposed both names. Named sections preserve them and their descriptions. At 390 × 844 the header and request panel covered drawing controls and attribution. At desktop width the alternative input covered zoom. Separate the targets and reserve space for attribution. |
| Home status (1) | The fallback was readable. A native output preserves the status and one tile-error handler avoids replacing the same message for every failed tile. |
| Review and result images (2) | Both image roles hid the attribution links in the observed accessibility tree. Tab skipped result markers and went directly to Leaflet. Labelled figures expose the links and the result markers now have individual names, coordinates and keyboard activation. A static image would lose those controls. |

With external tiles blocked, the original drawing, review and result views lacked a tile-failure message. The new messages keep instructions, validation and simulation context separate. Read-only maps still disable keyboard panning and editing. The marker popup still uses validated plain text.

### Verification

- Before implementation, the focused Web run failed the four expected markup assertions (19 passed). The Node result check observed keyboard disabled. The drawing fallback test failed and the home tile listener used repeated registration.
- After implementation, dotnet test tests/DarkVessels.Web.IntegrationTests -c Release --no-restore with the MapFirstShellTests, SelectionDraftFormTests, SelectionReviewMapTests and ResultDetailsTests filter passed all 23. The client fixture now preserves the initial submit type from the rendered fallback button.
- Ran the AGENTS.md solution commands with SDK 10.0.402, DOTNET_PROCESSOR_COUNT=2, serial build and tests. Restore with --disable-parallel -p:NuGetAudit=true -p:NuGetAuditMode=all --warnaserror passed. Strict Release build passed with zero warnings. Default tests passed (100 Domain, 277 Infrastructure, 144 Web, zero skipped). npm run test:client, dotnet format --verify-no-changes --no-restore and git diff --check origin/develop passed.
- Browser method. Replay the first successful-page fixture HTML of each focused test class on loopback with app CSS and JS, local Leaflet 1.9.4 matching the pinned script and stylesheet hashes, external tiles blocked and form submission disabled. Inspect Chrome's accessibility tree, tab from navigation into results, activate markers with Enter and Space, dismiss with Escape, then tab to attribution. Check selection zoom, disclosure, attribution and tile feedback by hit testing. Omit scripts to inspect static home text and open Alternative area input with Enter, then Tab into the labelled GeoJSON field.
- Observed both named markers, visible focus, popup activation and dismissal, retained marker focus, separate attribution links on both figures and readable blocked-tile messages on all four pages. Checked desktop and compact fixtures, including 390 × 844. Rechecked drawing controls at 320 × 640 after finding the narrower header wrapped. No screen-reader speech, live tiles, browser purchase, full JavaScript-disabled browser session, deployment or provider test claimed. PostGIS and container checks left to CI.

The other static findings remain separate decisions. For example, the client test files contain top-level Node assertions that execute through the repository runner even though the scanner flagged missing test cases. Rule matches alone do not measure user impact or the regression risk of changing existing contracts.

## Automatic passive workflow verification

18 December 2026 · DA-T1 through DA-T5 · Implementation on top of `a36f157`

The first run of `python3 -B scripts/dynamic-analysis/test_fixture.py` failed with the helper absent. A malformed report then exposed a missing version check. All nine offline tests passed after implementation. Checked the trigger block against CI and used independent synthetic responses for health, scope, redaction and missing-control cases. Bash syntax, YAML parsing, merged Compose JSON policy validation and whitespace checks passed. Docker Desktop was offline. Local tests do not establish hosted isolation, ZAP coverage, artifact expiry, cancellation or release event behaviour. Future deployment and active assessment remain out of scope.

## SEC-SCA-01

18 December 2026 · QR-16 and QR-07 · develop base 6924e68. GitHub confirmed alerts enabled (204), automated fixes off. Offline audit test first failed on the missing script. All nine cases then passed, including unavailable data and incomplete project counts. npm audit initially reported one critical and three moderate entries. Updating only cross-spawn in the lockfile from 7.0.6 to 7.1.2 cleared high/critical findings. Three moderate entries remain through glob, test-exclude and c8. No forced downgrade.

Local verification used a git archive plus changed workflow, audit and lock files because cloud placeholders stalled worktree reads. Both workflows parsed. SDK 10.0.402 audited 8/8 via bash scripts/audit-nuget.sh. dotnet list DarkVessels.sln package --vulnerable --include-transitive --no-restore reported no vulnerable packages from NuGet.org. npm ci --ignore-scripts --no-audit, npm audit --include=dev --audit-level=high --ignore-scripts and npm run test:client:coverage passed. Solution format verification, strict Release build (zero warnings), and default filtered tests passed (100 Domain, 277 Infrastructure, 144 Web). No local PostGIS, deployment or provider test. Hosted PR evidence is separate. Monday and dispatch execution await release to main.

Local verification for DA-01 through DA-06 on `4945e68` before integrating the dependency audit passed restore, format verification, strict Release build and all 521 default .NET tests. Hosted checks on the combined revision remain separate.

PR #76 run 50303284702 at `c30f7e0` failed at readiness and capture. Cleanup passed and upload was skipped. The ordinary CI container check passed. Switched collection to Web namespace loopback to eliminate host forwarding on internal networks. The failure stage alone did not establish the underlying cause.

PR #76 · [Hosted run 50304112098](https://github.com/mitanuriel/DarkVessels/actions/runs/50304112098) at `7d15638` passed in 2m49s with Web namespace loopback. ZAP 2.17.1 processed two fixture responses. Rule 10021 flagged the missing X-Content-Type-Options header on liveness at low risk. Readiness had no reported alert. Cleanup passed. Artifact 17229853614 contained only the sanitised JSON summary with a seven-day expiry. This is passive fixture evidence only.

Sonar reported 0% new coverage because the initial tests lived outside its discovery directory. Moved them to `tests/python/test_dynamic_analysis.py` and added independent positive and rejection cases. The focused run passed 13 tests. With coverage 7.13.4, `python -B -m coverage run --branch -m unittest discover -s tests/python` passed 23 tests and measured 95% for the helper. No threshold or exclusions changed. Recheck hosted results at the PR head.

## SEC-PG-01

18 December 2026 · PR #81 · QR-16 and QR-07. The audited restore on d616d9a reproduced NU1605. The spatial extension required provider 10.0.4 while Infrastructure referenced 10.0.3. Updating the provider alone exposed an EF Core minimum of 10.0.15. Integrated #80 at 1804049 and retained both Web project updates.

At a2e0d09, scripts/audit-nuget.sh audited 8/8. Tool restore, format verification, strict Release build and the default filtered tests passed (100 Domain, 277 Infrastructure, 144 Web). The DataSelectionDbContext migration check reported no model changes and noted dotnet-ef 10.0.13 was older than runtime 10.0.16. Docker was offline locally. Hosted PR checks cover PostGIS, container builds, passive fixtures and Sonar separately.

## SEC-SCA-02

18 December 2026 · QR-16 and QR-07 · base bba01e2. The local policy assertion first failed because .github/dependabot.yml was missing. After configuration, Python YAML and jsonschema checks against SchemaStore dependabot-2.0 passed. Assertions covered all three ecosystems, Monday 09:00 Europe/Copenhagen, develop targets, two open PRs per ecosystem, minor/patch groups, major exclusions and glob coverage of all eight project directories.

The solution audit covered 8/8. Format verification, strict Release build and default filtered tests passed (100 Domain, 277 Infrastructure, 144 Web). No local PostGIS or live-provider run. No dependency versions, workflows or secrets changed. The repository Dependabot secret list lacked SONAR_TOKEN. Configuration PR checks cannot prove bot credentials or scheduled execution. Verify the first generated PR after release to main.

## SEC-SCA-03

18 December 2026 · QR-16 and QR-07 · develop base 6235ecd. On Node 20.20.2 and npm 10.8.2, the baseline audit including development dependencies failed at the low threshold with three moderate entries from [glob](https://github.com/advisories/GHSA-c6wh-w8c3-cv3g) through test-exclude and c8. A direct glob replacement broke the older callback API during investigation. c8 12.0.0 alone still resolved glob 13. The scoped overrides also cover minimatch advisories [GHSA-g3hv-75wg-m249](https://github.com/advisories/GHSA-g3hv-75wg-m249) and [GHSA-c859-jr93-m5j4](https://github.com/advisories/GHSA-c859-jr93-m5j4).

After the lockfile update, npm ci --ignore-scripts --engine-strict, npm run test:client and npm run test:client:coverage passed. npm audit --include=dev --audit-level=low found zero vulnerabilities. The fresh TestResults/javascript/lcov.info matched the saved baseline byte for byte with cmp. Six scripts covered 687/730 lines, 27/27 functions and 199/222 branches. No changes to application scripts, test assertions or CI configuration.

Solution audit 8/8, format verification, strict Release build and default filtered tests passed (100 Domain, 277 Infrastructure, 144 Web). No local PostGIS or live-provider run. Hosted analysis and the published Sonar gate are separate PR evidence. Alert closure depends on release to main.

## Change 002 live Aarhus checkout

18 December 2026 · [Approved scenarios](../../specs/changes/002-live-preview-checkout/specs.md) · [Remaining work](../../specs/changes/002-live-preview-checkout/tasks.md)

Starting specification 9f66d2a, active baseline 105d8d3, tests 9add979, application ce2105d424dafbae6f707a6f4ab6f0e864504de1. Initial failures covered the redirect, status, area guidance, missing PNG and live composition. The controlled Aarhus request returned 404 before live discovery was connected. A failed Razor generation left an intermediate build without pages. Recompiling with shared compilation disabled restored the pages and the Web and test assembly copies matched.

**Local checks** on macOS with .NET SDK 10.0.402 and existing dependencies. No fresh restore or npm install. No hosted CI or deployment.

- Pass — `dotnet format DarkVessels.sln --verify-no-changes --no-restore`, `dotnet build DarkVessels.sln -c Release --no-restore --warnaserror -p:UseSharedCompilation=false -m:1` with no warnings, and `npm run test:client`.
- Pass — `dotnet test DarkVessels.sln -c Release --no-build --no-restore --filter 'Category!=PostGIS&Category!=LiveCopernicus&Category!=LiveCopernicusPreview'` ran 100 Domain, 278 Infrastructure and 147 Web checks.
- Mixed — sequential `dotnet test` on Infrastructure then Web with `-c Release --no-build --no-restore --filter 'Category=PostGIS'` using disposable Homebrew PostgreSQL 18.1 clusters. Web passed 22/22. Infrastructure passed 57/59. The exact legacy-schema checks in OperationalSchemaMigrationTests and OperationalSchemaBaselineAdopterTests rejected additional named NOT NULL constraints. No migration or schema checks were changed. The Compose PostgreSQL 17 profile was unavailable because Docker was down. Both temporary test clusters were verified idle and removed.
- Pass — focused Web filter `FullyQualifiedName~LiveAarhus` passed independently. The controlled provider supplied a synthetic PNG to the real Worker transaction. Duplicate confirmation created one order and one acquisition. Inline and download bytes matched the validated file. This test starts with a persisted selection.

**Authorised live run** in a separate loopback database. A temporary Kestrel launcher hosted the branch Web assembly and ran the confirmed-order Worker transaction in process with no retry policy. It restricted calls to the approved Aarhus polygon and dates. This differs from launching the standalone production Worker service. Credentials stayed on the server.

The Buyer used Alternative area input with the specified 24.999990 km² polygon and 2024-09-09 through 2024-10-09. Five offers were shown. The selected Sentinel-1 GRD scene was acquired on 2024-10-08 at 17:09:53 UTC. Confirmation showed Queued, then Succeeded without a manual refresh. The browser decoded the 256 × 256 radar PNG and the result showed the selected-area map, 62,784 bytes and both preview actions. Database counts were one order, one investigation and one result. Three catalogue searches and one acquisition succeeded, excluding authentication. The DKK 1,250 quote was simulated. No live download, quota balance, deployment or vessel detection claim is made.

## 2026-12-18 — Two-click selection proposal

At 3ba7c3e, reviewed US-01, US-15, AT-UX-05 and the selection map after observing the purchase action appear on a triangle. [Change 003](../../specs/changes/003-rectangle-selection/specs.md) proposes two clicks and an inward square constraint. Owner decision pending. Documentation only. No runtime tests, new browser checks or provider requests for this change. Earlier four-click examples describe the existing UI.

Pass — verified change 003 relative file links with Python pathlib and ran `git diff --cached --check` across seven documentation files.

## Selection and saved scene verification

2026-12-19 · feature/live-preview-checkout from 9235755, develop 9f0dd4d. Owner approved [003](../../specs/changes/003-rectangle-selection/specs.md) and [004](../../specs/changes/004-scene-viewer/specs.md). AI-assisted implementation and tests. The owner chose inward map squares and local preview controls with unchanged PNG downloads. No provider request, payment or acquisition in this run.

- Red first. `npm run test:client` caught the unlocked tool after an anchor, then stale polygon action positioning after removal. `dotnet test tests/DarkVessels.Web.IntegrationTests -c Release --no-restore --filter FullyQualifiedName~SelectionDraftFormTests` lacked Drawing tool. The synthetic LivePreview_ReopensSamePrivatePngAndDownloadsOnlyOnRequest test lacked the scene heading. The new client viewer test initially had no implementation.
- AT-RECT-01/02, AT-UX-05. Sign in as fixture Buyer on /selections/new. Block outside requests, serve pinned Leaflet locally and use the blank map. Chromium 1280 × 900 mouse and 390 × 844 emulated taps from (540,310) and (100,335) respectively, then +140,+70, produced a 70 × 70 square (73 × 73 including stroke). Toolbar and rail cleared the corners. Further click unchanged, Remove area cleared the field. Keyboard tool focus visible, vertical retry and Cancel worked, polygon accepted a fourth point. Date range 2024-09-09 to 2024-10-09 and Sentinel-1. Oversized unlocked rectangle rejected at 25 km² with date retained. Client tests independently use unequal projection scales and four directions.
- AT-RECT-03, AT-SEL-01..03, AT-UX-03. Centre the test map on 51.95655, 4.0526 at zoom 12. Click the pixels nearest the specified Rotterdam corners. GeoJSON corners (4.020996,51.975999) and (4.084167,51.937069) gave the same four bounds on purchase review to displayed precision. No POST before Continue. With scripts disabled, enter the exact catalogue ring via labelled alternative and press Enter to reach the same bounds. Disposable local PostgreSQL 18/PostGIS showed zero orders and jobs across runs.
- AT-VIEW-01/02. Run the synthetic PNG test on both routes, verify the bounds midpoint independently at 56.0050° N, 10.0050° E, UTC and byte-identical repeated downloads. Replay the rendered HTML with the synthetic test PNG and local assets in Chromium. Zoom twice, pan with ArrowRight, recenter at 4× and zoom out twice. Passed on desktop result and touch-emulated order, with no requests during interactions. Image and download available with scripts off. The order used tap controls and keyboard panning. No hardware touch, screen reader, live imagery, new resolution or deployment claim.

Pass — `npm run test:client`, `dotnet format DarkVessels.sln --verify-no-changes --no-restore`, `dotnet build DarkVessels.sln -c Release --no-restore --warnaserror` (zero warnings), and `dotnet test DarkVessels.sln -c Release --no-build --no-restore --filter "Category!=PostGIS&Category!=LiveCopernicus&Category!=LiveCopernicusPreview"` (100 Domain, 278 Infrastructure, 147 Web). Docker unavailable locally. PostgreSQL 17 migration and container checks require the hosted workflow. Live tests excluded.

At 27b0d6c [CI](https://github.com/mitanuriel/DarkVessels/actions/runs/50407584165) passed Verify, Hadolint and Containerize including 59 Infrastructure and 22 Web PostGIS tests on PostgreSQL 17. [Sonar](https://github.com/mitanuriel/DarkVessels/actions/runs/50407588436) reported 79.1% new coverage against 80% required. LCOV omitted both order progress and viewer scripts. Include both with named VM inputs. Chromium replay of a queued shell receiving a synthetic successful order showed hidden controls because inserted scripts were inert. A failed deferred-init test led to initialising on the terminal panel update. The 390 px replay then passed zoom, pan, recenter and fit without reload. Added queued Web checks and a 120-poll stop test.

After the polling fix, formatting, Release build and all 525 offline tests passed again. `npm run test:client:coverage` passed and LCOV recorded 39/39 order progress lines and 40/40 viewer lines.

## 2026-12-19 — Sentinel-2 scope review

Compared the initial MVP, plan and TDD-05 at be1d656 with develop 9fbd186, changes 002–004, fixture rules, outbound contract and Web/Worker collection checks. The MVP allowed both missions. Live checkout was later limited to Sentinel-1. [Change 005](../../specs/changes/005-sentinel-2-preview/specs.md) proposes a separately enabled optical option, one collection per live search and advisory tile cloud information. AI-assisted proposal pending owner decision. No baseline approval, runtime changes, live calls or image acquisition. Follow the [technical plan](../../specs/changes/005-sentinel-2-preview/plan.md) for evidence limits.

Pass — Python pathlib and regular-expression checks verified 20 local links including fragments, change dates, story references and six unique AT-S2 scenarios. `git diff --cached --check` passed. No runtime tests ran for this Markdown-only proposal.

## Sentinel-2 offline verification

19 December 2026 · [Change 005](../../specs/changes/005-sentinel-2-preview/tasks.md), approved after 0c3a3d8 on develop baseline 9fbd186. AI-assisted implementation and verification against [AT-S2-01 through AT-S2-06](../../specs/verification/acceptance-catalogue.md#sentinel-2-preview-scenarios--change-005). Reused the simulated DKK 1,250 quote. Optical remains opt-in.

- **Red then green.** The old collection guard rejected optical requests. The connected checkout test initially lacked the Sentinel-2 label. A generated downgrade discarded recorded cloud data. Tests now cover the collection guard, rendering and publication, one-order replay, protected routes for both sensors and refusal to discard even 0% cloud. Corrected the live form test configuration and the expected history after an empty-column downgrade.
- **Pass.** From the root, ran `dotnet restore DarkVessels.sln`, `dotnet format DarkVessels.sln --verify-no-changes --no-restore`, `dotnet build DarkVessels.sln -c Release --no-restore --warnaserror` and the CI DataSelectionDbContext `dotnet-ef migrations has-pending-model-changes` check. Snapshot current. EF tools 10.0.13 reported a version warning against runtime 10.0.16. Parsed outbound OpenAPI 1.1.0 with Ruby YAML.
- **Pass.** `dotnet test DarkVessels.sln -c Release --no-build --no-restore --filter 'Category!=PostGIS&Category!=LiveCopernicus&Category!=LiveCopernicusPreview'` passed 100 Domain, 298 Infrastructure and 150 Web tests. `npm ci --ignore-scripts` and `npm run test:client:coverage` passed including the optical script with distinct red, blue, opaque black, bright and masked pixels.
- **Local PostGIS.** Ran `dotnet test` with `-c Release --filter Category=PostGIS` on Infrastructure then Web against disposable PostgreSQL 18. Infrastructure passed 43 with 16 migration cases skipped before adding the downgrade test and the separate migration instance. With that instance 58 passed and two failed. Both legacy adoption checks reject additional PostgreSQL 18 NOT NULL constraints. Both focused downgrade cases passed. Web passed 23 including the two sensor paths. Check the supported PostgreSQL 17 profile in CI. No schema guard relaxed.
- **Browser pass.** Temporary loopback Kestrel test host with synthetic HTTP responses, private preview store, PostGIS and real Worker transaction. Chromium desktop 1280×900, 390×844 emulated touch and keyboard GeoJSON with scripts disabled. External requests blocked, Leaflet supplied locally. Switched a rectangle from radar to optical with dates intact and no automatic search. Reviewed cloud information, confirmed, followed progress automatically or by refreshing without scripts, opened and downloaded the result. Exercised local zoom and recenter with scripts. Reopened all three orders after restarting the host without further provider requests. Each journey used three stub catalogue responses and one stub Process response. Synthetic S2B_MSIL2A_TEST.SAFE at 2024-09-17 05:43:21 UTC, 12.5% tile cloud. The 256 × 256 test image normalised from 1,199 to 672 bytes. Inline and download bytes matched and decoded pixels matched the input. No harness, credentials or imagery committed.
- **Not run.** Real CDSE, physical touch hardware, optical image quality, performance and deployment. The controlled adapter examples do not establish live product ID or timestamp compatibility. No live quota used.

## Saved image controls verification

19 December 2026 · [Change 006](../../specs/changes/006-scene-viewer-controls/tasks.md) from develop 42fbf34. Specification commit 87d642a precedes the implementation. US-07 AC5, FR-08 and QR-17 link to [AT-VIEW-03/04](../../specs/verification/acceptance-catalogue.md#saved-image-controls--change-006).

- **Red then green.** Before implementation, `node tests/client/scene-viewer.test.mjs` failed on the absent initial Recenter state and `dotnet test tests/DarkVessels.Web.IntegrationTests -c Release --no-restore --filter FullyQualifiedName~LivePreview_ReopensSamePrivatePng` failed on the missing Reset view. Both passed after the change. The client test covers a cancelled drag, lost capture, native touch delegation and both immediate and deferred initialisation.
- **Resize regression.** In Chrome a first implementation accumulated up to 1.56 CSS pixels of error in 15 resizes. A failing rounded-scroll regression reproduced the drift. Preserving the normalised focus through rounding brought the maximum below one CSS pixel and restored the original position at the starting size.
- **Pass.** `dotnet restore DarkVessels.sln`, `dotnet format DarkVessels.sln --verify-no-changes --no-restore`, `dotnet build DarkVessels.sln -c Release --no-restore --warnaserror`, `dotnet test DarkVessels.sln -c Release --no-build --no-restore --filter 'Category!=PostGIS&Category!=LiveCopernicus&Category!=LiveCopernicusPreview'` (100 Domain, 298 Infrastructure, 150 Web), `npm run test:client:coverage` and `git diff --check`.
- **Browser pass.** Ran temporary Playwright scripts against the local Web executable and the two already completed Sentinel-2 orders. No Worker or real provider credentials. On each order and result page, enlarged to 2× and 4×, dragged in both directions, released outside the frame, resized while panned and centred, activated Recenter by keyboard and reset from both states to 1×. Verified disabled controls and no requests from the controls. Both pages downloaded byte-identical copies of the saved images with and without scripts. At 390 × 844 emulated touch, swipes and taps worked on both orders. A simulated initial queued page followed by a real stored order response exercised the existing status update script without a new job.
- **Limits.** No new provider requests, physical touch device, separate live radar trial or deployment. The protected Web test uses synthetic radar data. Hosted CI covers the tagged PostgreSQL 17 suites. No persistence or access change. Browser harnesses, private links and imagery stayed outside Git.

## 19 December 2026 · DEV-11 local deployment preparation

Baseline develop `42fbf34`. [Readiness and verification steps](../deployment/readiness.md). QR-13 / DV-DEP-01, partial evidence. Git worktree isolated from experiments. No runtime seeding change, deployment, external provider calls or secret provisioning.

- Red then green. `dotnet test tests/DarkVessels.Web.IntegrationTests -c Release --filter FullyQualifiedName~IdentityMigrationTests` initially found zero migrations. Generated the PostgreSQL Identity baseline with cached dotnet-ef 10.0.13 and EF Design 10.0.16 using temporary design-time scaffolding. Removed scaffolding from source, rebuilt and reran the model check successfully.
- Pass. Local cached restore, `dotnet build DarkVessels.sln -c Release --no-restore --warnaserror`, operational EF snapshot check and `dotnet format DarkVessels.sln --verify-no-changes --no-restore`. Offline `dotnet test DarkVessels.sln -c Release --no-build --no-restore --filter 'Category!=PostGIS&Category!=LiveCopernicus&Category!=LiveCopernicusPreview'` passed 100 Domain, 298 Infrastructure and 151 Web tests. Dependency audit remains a hosted check.
- Pass. Disposable PostgreSQL 18 Identity probe with no seed and repeat migration retaining a synthetic user. Compose static `config --services` resolved all four existing services using placeholders.
- Limits. Local Docker daemon unavailable. `dotnet test -c Release --no-build --filter Category=PostGIS` on PostgreSQL 18 passed 58 of 60 Infrastructure tests. Two exact legacy operational-schema checks rejected extra named NOT NULL constraints. A separate disposable PostgreSQL 18 Web run passed all 23 PostGIS tests. PostgreSQL 14 comparison blocked by incompatible local PostGIS 18 extension (60 Infrastructure and 23 Web setup failures). Both temporary clusters stopped. Use the hosted PostgreSQL 17 profile as the release-target check. Live, browser and remote deployment checks were outside this slice.

### Change 007 · Draft review, 19 December 2026

[Specification](../../specs/changes/007-deployment/specs.md) · [Plan](../../specs/changes/007-deployment/plan.md) · [Tasks](../../specs/changes/007-deployment/tasks.md). The initial model test and migration draft preceded this specification. Owner review and production wiring are pending. The separate deployment branch integrated develop 38367ce. Release build, format and 549 offline tests passed again at c3c9b8c. No deployment claim.

At 50a8df6 hosted CI and passive dynamic analysis passed. SonarCloud reported 0% new-code coverage against an 80% threshold. Added an offline PostgreSQL SQL-generation test for the seven Identity tables, required organization/display fields, absence of account insertion and reverse migration. Both focused Identity tests passed with OpenCover and targeted format verification. No rollback SQL was executed. Check [PR #86](https://github.com/mitanuriel/DarkVessels/pull/86/checks) for the current gate.

## DEV-11 · Production profile and Identity maintenance

[Runbook](../deployment/production.md) · [Change 007](../../specs/changes/007-deployment/specs.md) · DEP-02/03/04. Baseline 7401f04. Fresh storage and individual operator-created accounts with explicit role and organization. No local account import.

- Red. Five initial deployment tests failed on the previous cookie and configuration defaults. Maintenance and provisioning tests first failed to compile because their commands were absent. The static Compose test initially found no production file.
- Pass. Release build with warnings as errors, format verification, 566 offline .NET tests (100 Domain, 298 Infrastructure, 168 Web), bash syntax and python3 tests/check-deployment.py. The new tests cover untrusted forwarding, registration denial, invalid targets, roles and missing settings.
- Pass. Disposable PostgreSQL 18 Web PostGIS run (24 tests). Isolated schema tested legacy table rejection, repeat migration, duplicate denial, individual sign-in, secure cookie, protected selection and missing column rejection. Separate temporary loopback PostgreSQL, Web and Worker processes exercised both database roles and migrations twice, private synthetic account creation, grants, worker heartbeat, both health checks, login and selection page through a simulated HTTPS forwarding header. The cluster was stopped. No real accounts or persistent volumes were changed.
- Open. Local Docker Desktop and Colima stopped. Static Compose verification and the native loopback test do not verify the full production container topology, Caddy certificate issuance, remote deployment, backup or rollback. The standard hosted profile separately checks PostgreSQL 17 and fixture containers. No live provider requests.

At 3e69911 hosted verification, containerization, Hadolint and dynamic analysis passed. The quality gate flagged the runtime psql variable expressions in 30-roles.sql. Replaced interpolation with a separate noninteractive psql password step, switched CLI error output to async and repeated the disposable native startup test. Both roles connected with independent credentials, both migrations ran twice, the runtime permission checks passed, health was green and the synthetic user reopened the protected selection page.

## Production Compose rehearsal

Change 007, DEP-02–05. The application images were built from 70a95a5 for linux/amd64 on an isolated local Colima engine. The run used the [production procedure](../deployment/production.md), simulated data, fresh project-scoped volumes and PostgreSQL 17.11 with PostGIS 3.6.4. The only Compose overrides were the proxy platform and replacing its published ports with 127.0.0.1:18080 to 80 and 127.0.0.1:18443 to 443. DV_HOST was localhost. The HTTPS client trusted the temporary Caddy root only for this check.

- **Failure reproduced.** On clean network creation Web acquired 172.30.71.2 before Caddy. The proxy could not start. The new assertion in `python3 tests/check-deployment.py` failed because Web had no reserved edge address.
- **Correction.** Assigned Web 172.30.71.3 and kept the proxy and trusted peer at 172.30.71.2. The static check passed. Docker network inspection confirmed the two addresses after recreation.
- **Pass.** The wrapper initialized the two databases, roles and credentials. Both maintenance jobs ran twice. Identity started empty. The interactive helper created one synthetic Buyer. The restricted services started and both health endpoints returned healthy. Caddy validated its configuration. HTTP redirected with 308, a supplied HTTP forwarding header could not downgrade the HTTPS login redirect, registration returned 404 and an incorrect password did not grant access. An authenticated HTTPS request reached the protected selection page. Cookies carried Secure and HttpOnly.
- **Pass on repeat.** Recreated all four services and both networks while retaining named volumes. The original persistent cookie still opened the selection page and a fresh sign-in succeeded. The database contained one user. Captured service logs did not contain the synthetic passwords.
- **Limits.** This exercised local images and an HTTP client. Public DNS, public certificate issuance, remote firewall behavior, a real VM restart, full browser checkout and backup restoration remain separate checks.

## Copernicus coordinate boundaries

19 December 2026 · US-04, FR-08, AT-LIVE-01 · baseline `50c02c8`, .NET SDK 10.0.402.

The [Aarhus study](aarhus-aoi.md) records the separately authorised 18 December lookup and five previews. Chrome replay covered all five area buttons and the central footprint overlay. The study varied geographic area. The offline checks below vary the number of coordinates in a small polygon.

Adapted the pilot from `ae65bc1` to the current Sentinel-1 and Sentinel-2 catalogue tests. Both check each outgoing coordinate at the 512-position limit including closure. The Sentinel-1 Process test verifies the transmitted ring and successful acquisition. A 513-position ring must fail before token acquisition or preview storage.

- Pass. Ran `dotnet test tests/DarkVessels.Infrastructure.IntegrationTests -c Release --no-restore -warnaserror --filter 'FullyQualifiedName~CopernicusDataProviderTests|FullyQualifiedName~CopernicusProcessAcquisitionTests'` with 107 passing tests.
- Detection check. Used a temporary MSBuild import to compile a copy of CopernicusDataProvider with one guard changed per run. Rejecting 512 or admitting 513 failed both corresponding catalogue cases. Each equivalent Process change failed its corresponding acquisition test. All four temporary variants were detected.
- Pass. Rebuilt the unchanged adapter with the Release solution rebuild and warnings as errors. The AGENTS.md offline filter passed 569 tests (100 Domain, 301 Infrastructure, 168 Web). Format verification passed. No new live requests, browser session or local database test.

### Release and recovery rehearsal

DEV-11 / QR-13 / QR-16 / DEP-01, DEP-06, DEP-07. Application baseline `50c02c8edd899896ddcf65faa1021a938bef1021` on macOS, separate Colima engine, linux/amd64, PostgreSQL 17/PostGIS 3.6, fixture-only. The feature PR identifies the accompanying scripts. No production data was used.

- **Initial failures.** The contract, backup and gateway probes failed before their helpers existed. The first restore then collided with the already initialized PostGIS tiger schema. Preserving both new bootstrap databases under separate names allowed pg_restore to create clean databases. An offline test also exposed an implicit Bash error-handling issue on repeated INITIAL. Explicit refusal now covers that path.
- **Pass, local.** Built Web, Worker, Migrator and the PostGIS wrapper and tagged by the baseline SHA. Ran `bash scripts/verify-container-images.sh` and `bash deploy/smoke.sh` with the four images. Both migrations ran twice. Local Caddy HTTPS, live, ready, login and closed registration passed. The pinned proxy digest was retested. `python3 tests/check-deployment.py`, `bash tests/release.sh`, `bash tests/release-gateway.sh`, Bash syntax and actionlint 1.7.9 for all changed workflows passed.
- **Pass, isolated data.** Created a synthetic Buyer and operational heartbeat marker. The archive helper refused active writers. Paused the application, encrypted both custom dumps, key ring and release references with a disposable GPG key. Ran `backup-mac.sh` over a local SSH stand-in and compared the exact ciphertext. `restore.sh` refused a wrong checksum and an occupied target. A fresh restore from the Mac copy took 14 seconds through database and key recovery, excluding startup, transfer and browser verification. The marker survived. A local HTTPS client verified the prior cookie, wrong-password rejection, fresh login and protected map. The readiness probe returned 503 during startup and reached 200 on retry.
- **Pass, simulation.** Stubs exercised missing image, duplicate bootstrap, invalid receipt, failed migration, unhealthy HTTP response, schema mismatch, resume, rollback and receipt reuse. The tests do not exercise real SSH, registry permissions, Linux locking or migration compatibility between two different builds.
- **Open.** Hosted verification belongs to the feature PR. Publication, environment configuration, provisioning, remote SSH, public TLS, real release rollback, full saved-order recovery, browser checks and VM restart remain unverified. No live provider request was made. See the [runbook](../deployment/release.md).

### Clean VM delivery and recovery

DEV-11 / QR-13 / QR-16 / DEP-01–07. Automated local rehearsal of merged application revision `26535ce9796c159a448b5c4c95077baa23625afa`. The [repeatable procedure](../deployment/rehearsal.md) and [browser checks](../../tests/DarkVessels.Web.IntegrationTests/Deployment/deployment-browser.cjs) accompany this record. Two separate Colima profiles on one Mac simulated a builder and an empty Linux host. The target had two virtual CPUs, 4 GiB configured memory and a 24 GiB virtual disk. AMD64 containers ran under emulation. All accounts, organizations, orders and encryption keys were synthetic.

| Case | Local evidence | Outcome |
| --- | --- | --- |
| DEP-01 | Built Web, Worker, Migrator and PostGIS on the builder, then saved and loaded them into an empty engine. Verified the bundle checksum and all four AMD64 image IDs. Pinned Caddy was pulled separately. An absent migrator image failed with pulls disabled and the active Web ID stayed unchanged. Ran the offline release and gateway tests. | Pass locally. The gateway rollback used stubs. |
| DEP-02 | PostgreSQL 17 began with zero accounts. Provisioned two Buyers in distinct organizations. A duplicate and an invalid role were rejected. Repeated both migrations with an existing order and compared the full purchase and result records. An isolated one-column legacy Identity table was refused and remained unchanged. | Pass |
| DEP-03 | Chromium 156 completed the fixture area selection, simulated purchase, worker fulfilment, preview and simulated markers. Checked wrong password, protected login, registration disabled, original session, new login, anonymous and other-organization denial for order, result and preview. | Pass |
| DEP-04 | Only Caddy published ports, both on loopback. Used a temporary Caddy CA and certificate pin. Checked the Secure and HttpOnly login cookie, missing settings and absence of synthetic passwords in restored Compose logs. | Pass on loopback. Public DNS, firewall and TLS remain open. |
| DEP-05 | Stopped Worker for 65 seconds and stopped PostgreSQL separately. Each time live stayed 200 and ready returned 503. Both returned 200 after recovery. Full local VM stop/start to HTTPS readiness took 26 seconds. Original cookie, login and saved result survived the VM cycle and separate container recreation. | Pass with the recovery procedure below. Automatic recovery was incomplete. |
| DEP-06 | Paused writers and archived both databases, Data Protection keys and image references with GnuPG. The Mac held the encrypted copy. Restored to new volumes, confirmed original cookie and fresh login and matched SHA-256 hashes of the complete order and result rows. Rejected a wrong checksum and occupied project. | Pass locally. 14 seconds through database and key recovery, 19 seconds through HTTPS readiness, 23 seconds through browser verification, all measured from restore start. |
| DEP-07 | The GitHub checks on the merged baseline included successful Analyze and SonarCloud results. A single local Docker sample after checkout reported approximately 283 MiB Web, 189 MiB Worker, 121 MiB PostgreSQL and 61 MiB proxy. | Evidence for this fixture run only. No sustained load or target performance claim. |

**Observed failures and mitigations**

- Blocking every external asset hid the demo selection button because the page requires Leaflet. Used copies of the referenced Leaflet 1.9.4 JS and CSS verified against the page integrity hashes. External browser traffic, including map tiles, remained blocked. The separate GeoJSON input reached checkout even without Leaflet. Background imagery and live CDN availability were not tested.
- After the first database restart, readiness returned 200 and the saved order opened, but submitting another selection timed out in the browser. The Web logs showed PostgreSQL 57P01 connection termination. A subsequent run passed. Repeated the outage and restarted Web and Worker after PostgreSQL was healthy. The full browser verification then passed on the first attempt. The [operator procedure](../deployment/release.md#database-interruption) records this mitigation. Automatic recovery without intervention remains a risk.

**Decision.** Proceed with preparation of the approved host. Hold public release until the real GHCR and restricted SSH path, public network and certificate, host restart, independent backup transfer and compatible rollback between two distinct releases have been verified. This rehearsal did not publish packages, deploy to a public VM, use an external data provider or change application behavior.

**Hosted verification follow-up.** [PR #91](https://github.com/mitanuriel/DarkVessels/pull/91) at `ad0decf` passed the hosted jobs but the separate SonarCloud gate reported 0% new-code coverage against the 80% threshold. The only new executable file was the opt-in Playwright test outside the Web integration test project. Moved the identical browser test into that project so its test ownership is explicit. No coverage exclusions, thresholds or workflow settings were changed.

### Unified CD workflow verification

DEV-11 · QR-13 · QR-16 · DEP-01/04/06. The six required checks passed on main `9378a43`. [Publication 50524193677](https://github.com/mitanuriel/DarkVessels/actions/runs/50524193677) passed its container tests, logged into GHCR with package write permission and uploaded layers. GHCR denied the Web push. The private Web package had no tagged version and granted Actions admin access to this repository. There was no complete release artifact or deployment. The exact registry-side cause remains unverified.

- **Red.** At develop `25489da`, `bash tests/release.sh` passed the previous contract and failed the new single-workflow check. The new test also detected a missing production environment during implementation. A Docker 29 probe on the target showed that an image index and its AMD64 config have different IDs. The offline fixture reproduced the mismatch.
- **Green.** `bash tests/release.sh` checks manual inputs, the publishing and deployment permission boundary, the emitted manifest, both Docker storage layouts and rejection of a denied push, ambiguous digest, unconfirmed visibility, public package or wrong configuration. `bash tests/release-gateway.sh`, `python3 tests/check-deployment.py`, shell syntax checks, actionlint v1.7.9 and `git diff --check` passed locally.
- **Restricted IP preview.** The pinned Caddy 2.11.9 image on the VM rejected TLS without SNI. With the new default server name, the same loopback-only test verified the IP certificate using the exported public CA. The isolated proxy returned the expected HTTP 502 because the test had no Web backend. This verifies TLS negotiation only.
- **Open.** Hosted verification belongs to the feature PR. The owner must promote the reviewed change to main before the manual CD run can verify the new push, artifact, health checks and recovery. No provider request, public DNS or public TLS verification was performed.

### Manual delivery from main

DEP-01 · QR-13 · QR-16. On main `ab51ee9`, [delivery 50529557889](https://github.com/mitanuriel/DarkVessels/actions/runs/50529557889) passed the six checks, tested and published four private AMD64 images, and uploaded the release manifest. The Mac verified its revision and four digest references. This run used the original revision input. The hosted SSH job was intentionally skipped.

On develop baseline `0c5685d`, the new workflow contract rejected the required SHA field. A simulated develop dispatch also exposed a missing explicit exit in the main guard on macOS Bash 3.2. The workflow now compares the checked-out revision with the dispatch SHA, and the script explicitly rejects a wrong repository, ref, invalid revision or moved main. The deployment job still requires an explicit request and a receipt.

Local verification passed with `bash tests/release.sh`, `bash tests/release-gateway.sh`, `python3 tests/check-deployment.py`, shell syntax checks, actionlint 1.7.9 and `git diff --check`. .NET 10.0.402 restore, formatting, Release build and all 569 default tests passed. The local suite excluded PostGIS and live provider tests. Verification of a manual dispatch with default inputs awaits promotion to main. The gateway simulation does not establish VM health.

### Automatic main deployment

22 December 2026 · DEV-11 · QR-13 · QR-16 · DEP-01/04/06

**Baseline.** [Delivery 50961123274](https://github.com/mitanuriel/DarkVessels/actions/runs/50961123274) published the four AMD64 images for main `369a16c`. A separate trusted Mac upgrade used a fresh verified encrypted backup. Private HTTPS probes passed. Both saved orders, the investigations and the result matched their previous checksums. The live upgrade used the existing gateway. This evidence predates the automatic trigger.

**Red.** On develop `9ea725c`, the new contract rejected the manual-only workflow. The first polling simulation then exposed a failed checksum comparison that continued on macOS Bash 3.2. Explicit exits prevent an unverified artifact reaching the upgrade step.

**Green.** Offline tests cover the CI trigger, job permissions, attempt-specific confirmation, wrong sender, missing or tampered artifacts, stale main, failed backup, uncertain handoff and failed health checks. The Mac service was registered and checked the idle queue. Its independent verifier passed on the existing VM.

**Open.** Confirm the complete automated path after owner promotion. The isolated test restored both database dumps into the candidate PostgreSQL image. It did not restore the full encrypted archive or prove a two-version rollback. A clean host still needs separate verification of role initialization file permissions.

**Review.** The first PR analysis passed with 16 shell maintainability findings. Named parameters and explicit assertions address them. The updated simulation first failed against the old run directory variable. Both deployment suites, the Compose contract, actionlint 1.7.9 and the whitespace check then passed with the matching service interface. The setup instructions now reflect the private route.

### Private fixture upgrade

22 December 2026 · DEV-11 · QR-13 · QR-16 · DEP-01/04/06/07

**Delivery.** After [PR 99](https://github.com/mitanuriel/DarkVessels/pull/99), [CI](https://github.com/mitanuriel/DarkVessels/actions/runs/50959954154), [passive checks](https://github.com/mitanuriel/DarkVessels/actions/runs/50959954128), [analysis](https://github.com/mitanuriel/DarkVessels/actions/runs/50959954278) and the [quality gate](https://github.com/mitanuriel/DarkVessels/runs/157321918725) passed on main `369a16c`. [Delivery](https://github.com/mitanuriel/DarkVessels/actions/runs/50961123274) published four digest-pinned images. The hosted deployment job was skipped. The private service replay later verified the real artifact and main checks with a simulated job and status response.

**Installation.** The trusted Mac verified an encrypted backup and submitted its receipt and the matching image manifest separately through the existing gateway. The VM moved from `ab51ee9` to `369a16c`. The installed manifest matched the delivery artifact. Web, Worker, PostGIS and the proxy ran the expected images. Liveness, readiness and login returned HTTP 200 over private HTTPS. The schema and checksums for two orders, two investigations and one saved result matched after the upgrade. The VM remained fixture-only.

**Limits.** Both database dumps restored in isolation using the candidate PostGIS image. The changed image digest blocks one-command rollback to the prior release. A full encrypted archive restore, cross-version rollback, public TLS and the first end-to-end automated deployment remain unverified. [PR 100](https://github.com/mitanuriel/DarkVessels/pull/100) introduced the automatic path after this upgrade. Documentation checks cover the main trigger, evidence links and deployment contracts.

## 23 December 2026 · Five anonymous responses for passive analysis

[DA-T9](../../specs/changes/001-dynamic-analysis/tasks.md) extends the passive pilot from `92cdbb2`. The two JSON health APIs are the only anonymous JSON handlers in Web. Include the home, login and fixture registration HTML without submitting forms. AI-assisted test-first development exposed the two-response limit. All 24 Python tests passed after implementation, including synthetic severity decisions. Hosted verification is separate. This does not measure authenticated or deployed behaviour.

## 23 December 2026 · Passive findings and response headers

[DA-T10](../../specs/changes/001-dynamic-analysis/tasks.md) follows the [manual baseline](https://github.com/mitanuriel/DarkVessels/actions/runs/51338812874). ZAP reported rules 10038, 10020 and 10021. Eight failing HTTP cases drove the browser header policy. All eight passed after the change, with 577 default tests green and zero build warnings. The unchanged CI scanner provides the comparison. Offline tests do not establish browser rendering or deployed header behaviour.

## 23 December 2026 · Production scanning decision

The project retained passive dynamic application security testing in CI and excluded active scanning from the shared Hetzner deployment. A simulated checkout can still create a persistent order and queue work. Protecting those records and service availability matters even when no money changes hands.

The [OWASP Developer Guide](https://devguide.owasp.org/en/06-verification/02-tools/01-dast/) explains why automated tests provide partial coverage. [ZAP](https://www.zaproxy.org/getting-started/) warns of possible damage from active scanning, and [GitLab](https://docs.gitlab.com/user/application_security/dast/browser/set_up_dast_tutorial/) recommends a test server because automated actions can change production data. [NIST SP 800-115, executive summary](https://nvlpubs.nist.gov/nistpubs/legacy/sp/nistspecialpublication800-115.pdf#page=9) describes testing a duplicate system as a risk mitigation option. The decision reflects the risks of this deployment.

The [baseline](https://github.com/mitanuriel/DarkVessels/actions/runs/51338812874) and [header fix verification](https://github.com/mitanuriel/DarkVessels/actions/runs/51339987292) each covered five anonymous responses. Medium and low alert counts each fell from four to zero. Four informational observations remained. This comparison supports the header changes only. It cannot establish the security of authenticated journeys, business rules or production.

[DA-08](../../specs/changes/001-dynamic-analysis/specs.md#production-scanning-decision) remains a future improvement requiring separate approval and an isolated, disposable copy with synthetic data. The documentation review covered the cited guidance, local links and DA-T7. All 14 passive workflow tests passed on the documentation branch based on `6f34bec`. No active assessment took place.

## 23 December 2026 · Browser verification of DA-12

The [DA-T10 comparison](../../specs/changes/001-dynamic-analysis/tasks.md#da-t10--da-12) was already recorded in PR #104. This review closed the outstanding checkbox and tested the browser behaviour separately on `develop` at `4b7dd45`.

The Release Web build passed with zero warnings. Docker was unavailable, so the test used Kestrel on loopback in fixture mode with a fresh SQLite identity database per run, synthetic accounts and live access disabled. A temporary Playwright check used headless Chromium 156.0.8078.4 at 1440 × 960 with CSP enforcement enabled. Following the [asset verification procedure](../deployment/rehearsal.md), the browser received local copies of Leaflet 1.9.4 JS and CSS at the URLs referenced by the pages. Both SHA-256 hashes matched the Razor integrity attributes. Local PNG responses replaced external map tiles. All other external browser requests were blocked.

Two complete runs passed. Each rendered the public map, opened registration through navigation, registered a demo account and reached the selection map. After clearing cookies, the test signed in as a seeded buyer, zoomed and panned the map, drew and cleared a polygon, rectangle and square, and opened the demo draft review. The check verified rendered vector paths and closed GeoJSON rings. All seven HTML responses per run carried the enforcing policy. No CSP violation events, page exceptions or console errors were observed.

No selection was saved or order placed. This check covers the browser paths above. Live tile availability, the deployed HTTPS proxy, saved result maps and other browsers remain unverified.

## Verification record review

27 December 2026 · DEV-09/10/11 · US-04/07 · QR-13/16 · develop `26b698f`

This retrospective adds later observations to the dated entries above. The AI-assisted review compared the implementation, the original local trial record, GitHub checks and deployment statuses. No runtime or acceptance criteria changed.

### Live optical checkout

On 19 December, after [offline verification](#sentinel-2-offline-verification), the local Chromium session on [PR #84](https://github.com/mitanuriel/DarkVessels/pull/84) head `fdf5412` recorded two successful Sentinel-2 L2A acquisitions and zero retries. The Buyer selected an area and collection, confirmed a simulated purchase, viewed and zoomed the natural-colour preview and downloaded the PNG for each order.

| Area | Scene date | Reported tile cloud cover |
| --- | --- | --- |
| Aarhus Harbour | 30 June 2025 | 7.48% |
| Rotterdam Maasvlakte | 21 June 2025 | 0% |

The scene dates describe the imagery. The original launcher started the Release Worker and Web assemblies in separate local .NET processes with live mode and optical enabled. Both browser checks reported identical inline and downloaded bytes (130,363 and 167,642 bytes). The earlier radar launcher ran the Worker transaction inside Web. Neither trial verifies hosted live operation, real payment, image quality or comparative performance. [PR #85](https://github.com/mitanuriel/DarkVessels/pull/85) merged as `38367ce`. Its [saved-image checks](#saved-image-controls-verification) reused both completed orders without a new acquisition. The [18 December radar checkout](#change-002-live-aarhus-checkout) and [five-area measurements](aarhus-aoi.md) are separate Sentinel-1 observations.

### Private automatic upgrades

The [manual upgrade](#private-fixture-upgrade) at `369a16c` preceded the first automatic upgrade. The [main workflow](../../.github/workflows/cd.yml) follows successful main CI. The [private service](../deployment/release.md#release-procedure) checks the release, takes and verifies a fresh encrypted backup and reports the installed images and health for that run and attempt.

| Date in 2026 | Owner promotion | Main CI | Publication and private deployment |
| --- | --- | --- | --- |
| 22 December | [#102](https://github.com/mitanuriel/DarkVessels/pull/102) · `060aa06` · tag `v0.2.0` | [Passed](https://github.com/mitanuriel/DarkVessels/actions/runs/50972620783) | [50973236169](https://github.com/mitanuriel/DarkVessels/actions/runs/50973236169) passed |
| 23 December | [#107](https://github.com/mitanuriel/DarkVessels/pull/107) · `6a7400a` | [Passed](https://github.com/mitanuriel/DarkVessels/actions/runs/51386125500) | [51387080170](https://github.com/mitanuriel/DarkVessels/actions/runs/51387080170) passed |

Both attempt-1 commit statuses confirmed the release, running images and service health. [Production Compose](../../compose.production.yml) keeps Hetzner in fixture mode with live requests disabled. The 27 December credential renewal was reported separately as maintenance without deployment. Public DNS and public HTTPS, full restoration of the production archive, cross-version rollback and the complete browser business journey in CI remain unverified.

### Documentation checks

Compared `git ls-remote`, `gh pr view`, `gh run view` and GitHub commit statuses against the Web and Worker composition roots and release procedure. Both PostgreSQL 17 PostGIS steps passed for [#83](https://github.com/mitanuriel/DarkVessels/actions/runs/50409394115) and [#84](https://github.com/mitanuriel/DarkVessels/actions/runs/50484822617). The earlier PostgreSQL 18 failures remain in the original entries.

Baseline Python pathlib and regular-expression checks found six missing evidence references, an absolute local reference and a broken catalogue link. All 47 original repository map links resolved despite stale wording. No new local application tests, live requests, scans or deployments were run for this review.

Pass · Repeated the Python check across README, docs and specs Markdown excluding the Danish report. All 883 local links including fragments resolved, with 54 in the repository map. All six evidence references, change IDs 001–007 and the original logbook prefix passed. Followed README → repository map → Web/Worker, optical checkout test, production Compose and CD sources. Verified Markdown-only scope and `git diff --check`. External run results were checked separately through GitHub.

Follow-up · The first documentation draft applied the radar launcher description to both trials. Rechecking the 19 December process invocation and both Chromium outputs showed separate local processes and matching PNG bytes. Corrected the map, task and evidence summary. The rendered README and map also exposed the intended GitHub routes.

## GHCR publisher verification

27 December 2026 · [DEP-01](../../specs/changes/007-deployment/tasks.md#registry-job-credentials) · QR-06/13/16 · develop `ff6c52c`

**Observed baseline.** [PR #109](https://github.com/mitanuriel/DarkVessels/pull/109) merged as `9ceb4bf`. [Main CI](https://github.com/mitanuriel/DarkVessels/actions/runs/52047664200) and [CD attempt 1](https://github.com/mitanuriel/DarkVessels/actions/runs/52048127176/attempts/1) passed. Docker warned about unencrypted storage of the short-lived job token on the hosted publisher and logged credential removal on exit. The private deployment receipt confirmed the release, running images and service health. No independent probe was made during this review.

**Red.** The previous offline checks passed. The extended `ruby tests/cd-contract.rb` rejected Docker login and `bash tests/cd-publish.sh` failed because the publisher reused the existing Docker configuration. A first change used the default temporary path on macOS. Explicit use of the runner temporary directory fixed the isolation check.

**Green.** The owner approved the workflow change. The AI-assisted [publisher](../../deploy/publish.sh) now requests credentials only for ghcr.io through Docker's [helper protocol](https://docs.docker.com/reference/cli/docker/login/#credential-helper-protocol). Tests use synthetic values and check configuration contents, lookup for push and inspection, refused operations and hosts, missing identity, output and cleanup after success or failure.

- Passed both focused tests, Bash syntax, `bash tests/release.sh`, `bash tests/release-gateway.sh`, `python3 tests/check-deployment.py`, actionlint 1.7.9 and `git diff --check`. SDK 10.0.402 restore, format verification, Release build with warnings as errors and 577 default offline tests passed.
- Independently exercised the YAML publication step in a temporary local harness with Docker CLI 28.1.1 and Buildx 0.23.0. A simulated engine on a Unix socket verified synthetic credentials for four pushes. A loopback registry and a test-only hostname adapter exercised authenticated Buildx inspection. GitHub responses, images and tags were simulated. The five-line manifest matched the step summary. No token or storage warning appeared in captured output and the temporary configuration was removed.
- No local PostGIS run, live provider request, real GHCR push or Hetzner deployment for this change. Check the hosted publisher on the next owner-approved main release. The Mac and VM pull path is unchanged.
