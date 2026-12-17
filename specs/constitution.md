# DarkVessels constitution

## Purpose

DarkVessels demonstrates how an authenticated user selects a maritime area and time range, reviews an offer, confirms a simulated purchase, follows asynchronous fulfilment and inspects a labelled result. Keep this journey reproducible with fixtures. The project uses it to study software quality and delivery in an AI-assisted .NET project.

Use specification-driven development (SDD) to decide what users should observe. Use test-driven development (TDD) to demonstrate it. AI can propose requirements, code and tests. The approved criteria determine whether the result is correct.

## Principles

### 1. Start with the decision that governs the work

Follow validated owner decisions within the school project constraints. The [active specification](active/specs.md) defines scope and behaviour. The [plan](active/plan.md) explains technical choices. The [backlog](active/tasks.md) sequences delivery and records status. The [specification map](README.md) links to the UI, acceptance, fixture and HTTP details.

Keep the existing baseline together in `specs/active/`. For a significant new feature, take the next number in the [change index](changes/README.md). Use a stable path such as `specs/changes/001-short-feature-name/` and keep `specs.md`, `plan.md` and `tasks.md` together. Record the actual creation date as `Created: YYYY-MM-DD` in the specification and enter the same date and a link in the index.

Record material uncertainty in the affected plan or task and resolve it with the owner before implementing that behaviour. Existing code, earlier projects and AI suggestions cannot settle scope disputes. When a decision changes, link the earlier record to its successor and preserve the original evidence.

### 2. Specify one observable outcome at a time

Name the actor, preconditions, action and expected effect. State non-goals and priority. For a quality target, specify the measure, conditions and pass criterion. Include boundary inputs, failures and relevant permissions. For a rejection, say what the caller can see and which effects must never occur.

Keep story (`US-*`), functional (`FR-*`), quality (`QR-*`) and acceptance (`AT-*`) IDs stable. Follow the [traceability matrix](../docs/testing/traceability.md) from requirement to scenario, task, test and recorded result. A catalogue entry describes expected behaviour. Execution evidence shows what happened.

### 3. Keep maritime decisions deterministic and data safe

Express request bounds, ownership, offer validation and lifecycle transitions in testable code. The same inputs and policy must produce the same decision. Enforce access on the server even when the interface hides an action.

Keep checkout simulated. Distinguish fixture data from live imagery, preserve source provenance and label simulated markers wherever they appear. A marker is never evidence of a detected vessel. Keep credentials, personal data and sensitive provider payloads out of committed fixtures, logs and reports.

### 4. Work test first in small, reviewable steps

For a behaviour change, update the specification and [acceptance scenarios](verification/acceptance-catalogue.md) first, then the plan and tasks. Choose one useful change that can be demonstrated independently.

1. **Red.** Derive the expected result from the criterion. Write or extend the smallest relevant test and observe it fail for the intended reason.
2. **Green.** Implement the smallest approved change that passes. Preserve assertions, access checks and safety limits.
3. **Refactor.** Improve the design, rerun affected checks and review the diff against the original scenario.

For documentation or internal improvements, record the intended result and verification in the plan or task. Check links, terminology and consistency for documentation changes. Leave product requirements unchanged when behaviour is unchanged.

### 5. Check AI-generated work independently

Before accepting a generated test, identify a plausible bug it should catch. Derive the expected value from the approved example without calling the production calculation. Review the inputs, assertions and observable side effects even when the code and tests agree.

| Approved scenario | What to verify independently |
| --- | --- |
| [Repeated confirmation](verification/acceptance-catalogue.md#at-chk-02--create-exactly-one-order-and-queued-investigation-on-confirmation) · US-11, FR-03, FR-04, AT-CHK-02 | Submit the same valid confirmation twice. Query persisted state for one linked order and one queued investigation. Two successful redirects could hide duplicate work. |
| [Cross-organisation access](verification/acceptance-catalogue.md#at-auth-03--prevent-cross-organisation-disclosure) · US-00, FR-18, QR-14, AT-AUTH-03 | Request another organisation’s record directly by ID. Verify a safe denial or not-found response and absence of record metadata. A hidden menu item cannot prove access control. |

Summarise the AI contribution, the decision taken and the independent check in the task or [logbook](../docs/thesis/logbook.md). Preserve enough evidence to reproduce the result without exposing sensitive inputs.

### 6. Match each claim to its test environment

Follow the [test strategy](../docs/testing/test-strategy.md). Default tests run offline with [safe, versioned fixtures](verification/fixture-contract.md). Control clocks, identifiers and provider responses. Missing configuration must never trigger a live request.

| Claim | Evidence |
| --- | --- |
| Domain and lifecycle rules | Fast xUnit tests with explicit expected outcomes, including boundary values and invalid transitions. |
| Persistence, spatial validation, checkout and resource access | Run the [disposable PostGIS profile](../docs/testing/postgis-integration.md) sequentially for Infrastructure and Web. In-memory tests cannot prove database behaviour. |
| User experience | Test markup and client logic directly. For browser claims, exercise the fixture journey in a browser using stable labels or coordinates. Check validation messages, keyboard access and safe fallbacks. |
| HTTP behaviour | Keep [inbound health](contracts/operational-health.openapi.json) separate from the [outbound provider subset](contracts/copernicus-sentinel-hub.openapi.yaml). For approved changes, update the specification, OpenAPI description and offline tests before runtime code. Preserve operation IDs and check status codes, schemas and security. Use controlled provider responses. |

Keep live Copernicus checks bounded, separately authorised and opt-in. Report live, performance and deployment outcomes only from direct observations in the corresponding environment.

### 7. Review the evidence before integration

Use the [delivery routine](../docs/requirements/delivery-routine.md) and [agent guide](../AGENTS.md) for approvals, GitFlow and release authority. An agent may review and merge a feature PR into `develop` after resolving blocking feedback and satisfying required reviews and checks on the current head. Only the owner may open and merge a release PR from `develop` to `main`. Deployment remains a separate decision.

Check [CI verification](../docs/testing/ci-pipeline.md), container checks, Sonar analysis and the actual SonarCloud quality gate. Coverage shows which code the tests executed. [Targeted mutation testing](../docs/testing/mutation-testing-feasibility.md) can reveal missed faults. Investigate survivors within the measured scope. Neither metric establishes acceptance or changes an approved gate.

Record exceptions in the affected plan or task with the reason, scope, risk, compensating check and closure condition. Existing approvals and mandatory gates still apply.

## Review checklist

- **Ready** — Identify the scope, non-goals, IDs, fixtures, expected outcomes, test layers and approval boundaries. Resolve material questions.
- **Verified** — Review the diff against the criteria. Under QR-01, each P0 functional requirement needs an automated acceptance test specified before implementation and passing before feature completion.
- **Recorded** — Update the task, logbook and relevant [evidence index](../docs/thesis/evidence-index.md). Include the revision, commands, results and limits. Distinguish **pass**, **fail**, **not run** and **blocked**. Keep unmet criteria open.
