# DarkVessels — Thesis Evidence Index

**Status:** Active evidence map — early local and first hosted CI/SonarQube results recorded; no deployment, Hetzner, or live-provider result claimed\
**Purpose:** Map the final thesis/report themes to the evidence that must be collected while the isolated mock/test environment is planned, built, tested, deployed, and evaluated.

**Related documents:** [evidence logbook](logbook.md) · [product specification](../requirements/specs.md) · [technical plan](../requirements/plan.md) · [task backlog](../requirements/tasks.md)

## Evidence map

| Thesis/report theme | Working question | Evidence to collect | Current log/artifact references |
| --- | --- | --- | --- |
| Isolated reconstruction | Can the relevant technical principles be reconstructed without reproducing the startup's proprietary platform? | Scope boundary, architecture decision, container topology, fixture contract, explicit exclusions. | `LOG-2026-11-02-01`, `LOG-2026-11-02-02`, `LOG-2026-11-02-06`, `LOG-2026-11-02-09`, `LOG-2026-11-02-10`; plan §§1–3 and the local test profile. |
| TDD and software quality | Does test-first development provide traceable evidence that P0 behaviour works? | Acceptance-test catalogue, red-green-refactor examples, test reports, regression findings, test-layer rationale, quality limitations. | `LOG-2026-11-02-04`, `LOG-2026-11-02-05`, `LOG-2026-11-02-07`, `LOG-2026-11-02-08`, `LOG-2026-11-02-09`, `LOG-2026-11-02-11`, `LOG-2026-11-02-12`, `LOG-2026-11-03-01`, `LOG-2026-11-03-02`, `LOG-2026-11-03-03`, `LOG-2026-11-03-04`, `LOG-2026-11-03-05`, `LOG-2026-11-03-06`, `LOG-2026-11-03-07`, `LOG-2026-11-03-08`, `LOG-2026-11-04-01`, `LOG-2026-11-04-02`, `LOG-2026-11-04-03`, `LOG-2026-11-04-04`, `LOG-2026-11-04-05`, `LOG-2026-11-04-06`, `LOG-2026-11-04-07`, `LOG-2026-11-05-01`, `LOG-2026-11-05-02`, `LOG-2026-11-09-01`, `LOG-2026-11-09-02`, `LOG-2026-11-10-01`, `LOG-2026-11-10-02`, `LOG-2026-11-10-03`, `LOG-2026-11-10-04`, `LOG-2026-11-10-05`, `LOG-2026-11-10-06`, `LOG-2026-11-10-07`, `LOG-2026-11-10-08`, `LOG-2026-11-10-09`; domain/lifecycle/fixture/checkout/PostGIS/web-session/claims-context/resource-read/date-bound/GeoJSON-WGS84-translation/composite-draft-validation/source-policy-snapshot/selection-creation-boundary/input-and-review-map/review-map-fallback-and-client-geometry/fresh-database-create-no-write-and-review/keyboard-AOI-alternative/phase-boundary/bounded-fixture-offer-catalogue/semantic-fixture-offer-matching/authorised-offer-review/trusted-checkout-aggregate/durable-fixture-checkout/protected-checkout-and-order-status/concurrent-checkout-recovery/opaque-fixture-outcome evidence. |
| Integration quality | Do the web app, PostGIS database, worker, and provider boundary work together correctly? | Real PostGIS integration results, fixture worker lifecycle, correlation IDs, defects found/fixed, negative/error-path tests. | `LOG-2026-11-02-09` proves the narrow AOI persistence seam; `LOG-2026-11-03-01` proves one persisted fixture-processor `no_data` path; `LOG-2026-11-03-02` and `LOG-2026-11-03-05` prove persisted-resource access; `LOG-2026-11-03-08` proves read-only topology/geographic-area validation; `LOG-2026-11-09-01` proves the current fresh `text[]`/source-mode/AOI round trip plus Web/PostGIS authenticated creation, safe no-write, and persisted review-map HTTP paths; `LOG-2026-11-10-03` proves an offline embedded-fixture matcher; `LOG-2026-11-10-04` proves ordinary-Web read-to-discovery sequencing and safe fixture offer/no-offer rendering; `LOG-2026-11-10-05` establishes typed server-trusted checkout data; `LOG-2026-11-10-06` proves a local PostGIS checkout service writes one order/queued job for an authorised offer, returns that same order for sequential replay, and leaves zero records for no-offer, unknown-offer, and invisible-selection attempts; `LOG-2026-11-10-07` proves the protected WebApplicationFactory/PostGIS checkout route, safe denial/no-offer paths, sequential HTTP replay, and protected queued-order presentation; `LOG-2026-11-10-08` proves controlled concurrent unique-key recovery and a valid checkout GET with no persistent side effect; `LOG-2026-11-10-09` proves that a checkout-compatible opaque `outcome-no-data` resolves from the embedded v1 outcome contract and reaches a persisted safe terminal state. Success/result views and browser execution remain planned: `DEV-06`, `DEV-10`. |
| Reproducible infrastructure | Can the stack be recreated consistently across local, test, CI, and server environments? | Compose files, image/version identifiers, service-role diagram, migration state, start/restart procedure, configuration matrix. | `LOG-2026-11-02-09` and `LOG-2026-11-03-01` record the local disposable PostGIS profile, image digest, and two focused integration proofs only. CI/server reproducibility remains planned for `DEV-11`. |
| Configuration and secrets | Are environment differences and secrets handled safely? | Redacted environment/configuration design, secret injection approach, test proving no secret leakage, documented constraints. | `LOG-2026-11-02-06`, `LOG-2026-11-02-09`, `LOG-2026-11-03-02`, `LOG-2026-11-03-03`; the test password is runtime-generated and never committed, while no live/server secret test has run. |
| CI/CD and quality gates | Are build, test, image, and deployment steps automated and verifiable? | Workflow files, trigger rules, test/lint/build reports, image tags/digests, failed-run evidence, deployment outcome. | `LOG-2026-11-02-10`, `LOG-2026-11-11-07`, and `LOG-2026-11-11-08` record the owner-approved CI definition, local preflight, first hosted push/PR results, and passed SonarQube Cloud quality gate; `LOG-2026-11-11-09` records the verified removal of duplicate feature-push CI feedback, `LOG-2026-11-11-10` records the PostGIS TCP-readiness correction, and `LOG-2026-11-11-11` records the Sonar coverage-contract correction for tagged PostGIS tests. Branch-protection enforcement, image, and deployment evidence remain pending. |
| Headless Hetzner deployment | Does the isolated platform deploy, verify, stop/start, and recover on the designated server? | Redacted topology, deploy checklist, remote health/readiness proof, restart/recovery/rollback observation. | `LOG-2026-11-02-10`; intentionally deferred to owner-present `DEV-11` work. |
| Performance and stability | What effect do bounded AOI/time queries and preview handling have on work performed? | Protocol, immutable input description, source mode, product count, durations, byte counts where available, worker outcomes, limitations. | `LOG-2026-11-02-05`, `LOG-2026-11-02-06`; strategy/design only. Measurement remains planned for `DEV-09`, `DEV-10`. |
| Monitoring and operational visibility | Can failures and degraded dependencies be diagnosed safely? | Health/readiness checks, safe lifecycle logs, correlation identifiers, error categories, measurement gaps. | `LOG-2026-11-02-06`; implementation evidence remains planned for `DEV-08`, `DEV-10`. |
| Critical reflection | What remains outside scope and what would be needed for production-scale use? | Rejected choices, incidents, failed experiments, limitations, security/operational trade-offs, further-work proposals. | Continuous: all log entries. |

**Latest update:** [`LOG-2026-11-11-12`](logbook.md#log-2026-11-11-12--fixture-success-result-preserves-selected-offer-provenance) records the local TDD and PostGIS proof that a successful fixture result preserves provenance from the selected-offer snapshot. Protected result presentation, marker rendering, failed outcomes, browser evidence, and hosted-worker proof remain separate work.

## Evidence quality checklist

Before treating an item as report evidence, confirm that it:

1. identifies the environment, inputs, and relevant version/commit safely;
2. distinguishes planned work from observed result;
3. can be traced to a logbook entry and supporting artefact;
4. includes negative results or limitations when applicable;
5. contains no secret, token, personal data, or sensitive host information; and
6. does not present fixture/simulated data as live scientific analysis.

## Report-writing rule

The final thesis/report will be drafted from the logbook and evidence index after sufficient evidence exists. It must distinguish:

- historic startup context from DarkVessels results;
- planned architecture from implemented behaviour;
- fixture-mode evidence from live-Copernicus evidence; and
- measured results from interpretation or future-work recommendations.
