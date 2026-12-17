# DarkVessels specification constitution

Use these principles to specify, test and review changes to the fixture-first maritime data-ordering prototype. Product behaviour belongs in the validated specifications.

## 1. Keep one source for each decision

Follow validated owner decisions within the school project constraints. Start with the [platform specification](active/specs.md) and use the [specification index](README.md) to find related sources. UI, acceptance, fixture and HTTP contracts refine the approved behaviour. Resolve material conflicts with the owner before implementing the affected behaviour. Existing code, historical projects and chat summaries cannot settle a scope dispute.

Keep existing features together in `specs/active/` without backfilling individual specifications. For each significant new feature, use the next three-digit number and a short name, starting with `specs/changes/001-short-feature-name/`. Keep the path stable. Record `Created: YYYY-MM-DD` in the new `specs.md` and add the same date and a link to the specification in the [change index](changes/README.md).

Keep three files together in each folder.

- `specs.md` defines the user outcome, scope, non-goals, priority and acceptance criteria.
- `plan.md` records technical choices, affected boundaries, risks and verification approach. See the [active plan](active/plan.md).
- `tasks.md` sequences small changes and links each to its criteria, status and evidence. See the [active backlog](active/tasks.md).

Keep explanations, runbooks and research evidence in `docs/`. Link to shared rules where they apply. Follow the [delivery routine](../docs/requirements/delivery-routine.md) for GitFlow, review and release and [AGENTS.md](../AGENTS.md) for agent responsibilities and approval boundaries.

## 2. Make each requirement testable

Write one observable behaviour per requirement. Name the actor, conditions and expected effect. For a quality target, specify the measure, conditions and pass criterion. Keep deferred work outside current acceptance criteria.

Preserve stable story (`US-*`), functional (`FR-*`), quality (`QR-*`) and acceptance (`AT-*`) identifiers. Use the [traceability matrix](../docs/testing/traceability.md) to connect applicable requirements to scenarios, tasks, executable tests and results. Distinguish a specified scenario from one that has run.

Use Given/When/Then when it clarifies the setup, action and outcome. Cover success, boundaries, errors and relevant permission checks. For rejection, assert both the safe response and the absence of prohibited effects.

> **Checkout example from the [acceptance catalogue](verification/acceptance-catalogue.md) · US-11, FR-03, FR-04, AT-CHK-02**
>
> **Given** a valid selection and an available offer chosen by its owner, **when** the owner submits the same purchase confirmation twice, **then** exactly one order and one queued investigation exist.

## 3. Specify before implementing

For behaviour changes, update the specification and acceptance scenarios first, then the plan and tasks. For documentation or internal improvements, record the intended change and verification in the plan or task without altering product requirements.

1. **Red.** Add or extend the smallest relevant test. Confirm it fails for the expected reason.
2. **Green.** Implement the smallest approved change that satisfies the criterion.
3. **Refactor.** Improve the design while keeping relevant tests green. Rerun affected checks and review the diff against the scenario.

For documentation alone, check links, terminology and consistency against the governing sources. Record the checks actually performed.

## 4. Test at the boundary that can prove the claim

Default tests **MUST** run offline with safe, versioned fixtures. Control time, identifiers and provider responses. Fail closed if configuration is missing. Follow the [test strategy](../docs/testing/test-strategy.md) when choosing layers.

| Claim | Evidence |
| --- | --- |
| Domain rules and lifecycle | Fast xUnit tests with deterministic inputs and explicit expected outcomes. |
| Integration and persistence | Use test host checks for server policies. For database boundaries, run the [disposable PostgreSQL/PostGIS profile](../docs/testing/postgis-integration.md) sequentially across Infrastructure and Web. In-memory substitutes cannot establish spatial or persistence behaviour. |
| User interface | Check markup and client logic directly. Exercise critical journeys in a fixture-mode browser for browser claims, using stable labels or coordinates. |
| HTTP contracts | Keep inbound operational and outbound vendor OpenAPI descriptions separate. For approved changes, update the specification, description and offline contract tests before runtime code. Preserve operation IDs and check status codes, schemas and security. Use a controlled fake for vendor calls. |

## 5. Review the evidence independently

Follow the [CI verification profile](../docs/testing/ci-pipeline.md) for static analysis, coverage and quality gates. Check the actual gate result for the revision under review. Preserve thresholds, assertions and safeguards. A successful scanner run alone cannot establish that the gate passed.

[Targeted mutation testing](../docs/testing/mutation-testing-feasibility.md) is optional. Use it to assess whether tests detect specific faults. Record the measured scope and investigate survivors. A mutation score neither proves correctness nor creates a universal gate.

Treat AI-generated specifications, code and tests as proposals. During human review, derive expected results from the approved criteria and check for shared assumptions in implementation and assertions. Apply the existing review rules.

## 6. Protect data and state limits

Keep live Copernicus access and deployment under separate owner authorisations. Neither follows from a passing build or merge. Use disposable test data, preserve persistent data and keep secrets, personal data and sensitive provider payloads out of fixtures, logs and reports.

Record the revision, commands, observed outcomes, skipped checks and limits in the task and [logbook](../docs/thesis/logbook.md). Update the [evidence index](../docs/thesis/evidence-index.md) where relevant. Distinguish **pass**, **fail**, **not run** and **blocked**. A skipped check remains unverified. Report live, browser, deployment and performance outcomes only from corresponding observations.

## 7. Make exceptions and replacements visible

Record a deviation in the affected plan or task with the rule, reason, scope, risk, compensating check and condition for closing it. Existing approvals and mandatory gates still apply. When replacing a decision, mark the old entry as superseded and link to its successor and rationale. Preserve historical evidence and never reuse retired IDs.

## Review checklist

Use these self-checks when implementing or reviewing a change.

- **Ready** — Identify the scope, non-goals, relevant IDs, fixtures, expected outcomes, test layers and safety constraints. Resolve material questions before implementation.
- **Done** — Trace the diff to the criteria and provide reproducible checks. Each P0 functional requirement **MUST** have a passing automated acceptance test before feature completion. Keep unmet criteria open and report outstanding verification explicitly.
