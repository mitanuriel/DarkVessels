# DarkVessels — Thesis Evidence Logbook

**Status:** Living factual record\
**Purpose:** Capture decisions, experiments, test outcomes, operational observations, and limitations while DarkVessels is planned and built. This logbook is raw evidence for the final thesis/report; it is not polished thesis prose.

**Related documents:** [product specification](../requirements/specs.md) · [technical plan](../requirements/plan.md) · [task backlog](../requirements/tasks.md) · [evidence index](evidence-index.md)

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

- Technical plan: [plan.md](../requirements/plan.md)
- Task backlog: [tasks.md](../requirements/tasks.md)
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

- Technical decision: [plan.md](../requirements/plan.md#1-decision-record)
- Scope guardrails: [plan.md](../requirements/plan.md#3-scope-guardrails)
- Foundation gate: [plan.md](../requirements/plan.md#phase-1--net-test-foundation-and-safety-gate)
- Backlog record: [tasks.md](../requirements/tasks.md#phase-1--technical-planning-and-architecture)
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
- Acceptance-test catalogue: [acceptance-catalogue.md](../testing/acceptance-catalogue.md)
- Backlog update: [tasks.md](../requirements/tasks.md)
- AI assistance and independent verification: AI assisted the scenario drafting. The catalogue was checked against every P0 story acceptance criterion in [specs.md](../requirements/specs.md); no test execution or implementation result was inferred from the documents.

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

- Fixture contract: [fixture-contract.md](../testing/fixture-contract.md)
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
