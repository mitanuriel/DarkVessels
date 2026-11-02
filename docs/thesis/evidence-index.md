# DarkVessels — Thesis Evidence Index

**Status:** Initial evidence map — no empirical platform results recorded yet\
**Purpose:** Map the final thesis/report themes to the evidence that must be collected while the isolated mock/test environment is planned, built, tested, deployed, and evaluated.

**Related documents:** [evidence logbook](logbook.md) · [product specification](../requirements/specs.md) · [technical plan](../requirements/plan.md) · [task backlog](../requirements/tasks.md)

## Evidence map

| Thesis/report theme | Working question | Evidence to collect | Current log/artifact references |
| --- | --- | --- | --- |
| Isolated reconstruction | Can the relevant technical principles be reconstructed without reproducing the startup's proprietary platform? | Scope boundary, architecture decision, container topology, fixture contract, explicit exclusions. | `LOG-2026-11-02-01`, `LOG-2026-11-02-02`, `LOG-2026-11-02-06`; plan §§1–3 and architecture drafts. |
| TDD and software quality | Does test-first development provide traceable evidence that P0 behaviour works? | Acceptance-test catalogue, red-green-refactor examples, test reports, regression findings, test-layer rationale, quality limitations. | `LOG-2026-11-02-04`, `LOG-2026-11-02-05`, `LOG-2026-11-02-07`; catalogue, fixture/test strategy, and first DateRange red-green evidence. |
| Integration quality | Do the web app, PostGIS database, worker, and provider boundary work together correctly? | Real PostGIS integration results, fixture worker lifecycle, correlation IDs, defects found/fixed, negative/error-path tests. | Planned: `DEV-01`, `FND-01`, `DEV-06`. |
| Reproducible infrastructure | Can the stack be recreated consistently across local, test, CI, and server environments? | Compose files, image/version identifiers, service-role diagram, migration state, start/restart procedure, configuration matrix. | `LOG-2026-11-02-06`; architecture design is in review. Runtime evidence remains planned for `DEV-11`. |
| Configuration and secrets | Are environment differences and secrets handled safely? | Redacted environment/configuration design, secret injection approach, test proving no secret leakage, documented constraints. | `LOG-2026-11-02-06`; security/UI/operations draft. |
| CI/CD and quality gates | Are build, test, image, and deployment steps automated and verifiable? | Workflow files, trigger rules, test/lint/build reports, image tags/digests, failed-run evidence, deployment outcome. | Planned: `DEV-10`, `DEV-11`. |
| Headless Hetzner deployment | Does the isolated platform deploy, verify, stop/start, and recover on the designated server? | Redacted topology, deploy checklist, remote health/readiness proof, restart/recovery/rollback observation. | Planned: `DEV-11`. |
| Performance and stability | What effect do bounded AOI/time queries and preview handling have on work performed? | Protocol, immutable input description, source mode, product count, durations, byte counts where available, worker outcomes, limitations. | `LOG-2026-11-02-05`, `LOG-2026-11-02-06`; strategy/design only. Measurement remains planned for `DEV-09`, `DEV-10`. |
| Monitoring and operational visibility | Can failures and degraded dependencies be diagnosed safely? | Health/readiness checks, safe lifecycle logs, correlation identifiers, error categories, measurement gaps. | `LOG-2026-11-02-06`; implementation evidence remains planned for `DEV-08`, `DEV-10`. |
| Critical reflection | What remains outside scope and what would be needed for production-scale use? | Rejected choices, incidents, failed experiments, limitations, security/operational trade-offs, further-work proposals. | Continuous: all log entries. |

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
