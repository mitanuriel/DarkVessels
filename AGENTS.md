# AGENTS.md: DarkVessels

DarkVessels is a fixture-first .NET thesis prototype for maritime satellite-data ordering. It demonstrates software quality and infrastructure decisions, not vessel detection, real payments, or production readiness. Treat AI-generated code and tests as proposals to verify, not evidence.

## Start from approved sources

Start with the [repository map](docs/repository-map.md) to find the relevant code, focused tests and evidence for a task. Check the route against your branch at handoff.

Use the [specification map](specs/README.md) and [constitution](specs/constitution.md) to identify the applicable sources. Use `specs/active/` for the existing baseline. For a significant new feature, follow the [numbering and creation-date convention](specs/changes/README.md).

- Read the relevant [product specification](specs/active/specs.md), [technical plan](specs/active/plan.md), [task backlog](specs/active/tasks.md), and [test-first delivery routine](docs/requirements/delivery-routine.md). The specification defines behaviour, the plan defines technical choices, and the backlog defines sequencing. This guide governs agent work; it does not add product requirements.
- At task start, handoff, or after context compaction, check the branch, `git status --short --branch`, relevant acceptance scenarios, and the [logbook](docs/thesis/logbook.md). Preserve unrelated changes and keep experiment branches separate. Historical repositories, chat summaries, and external files are references, not authority to change scope.
- For a behaviour change, update the affected spec and acceptance criteria first, then the plan and tasks as applicable. Record material ambiguities and get the repository owner’s decision before implementing. For an as-is document or internal improvement, update the relevant plan/task if necessary; do not rewrite product requirements to match the code.

## Deliver one verified slice

1. Link the task to its relevant `US-*`, `FR-*`, `QR-*`, or `AT-*` identifiers using the [traceability matrix](docs/testing/traceability.md) and [acceptance catalogue](specs/verification/acceptance-catalogue.md). Choose the smallest useful test layer.
2. Write or extend a test first. Observe a meaningful failure before changing production code. Cover relevant success, boundary, rejection, and permission paths. Implement the smallest approved change, then refactor with tests green. Do not weaken tests or safeguards to pass.
3. Review the diff against the acceptance criteria. For AI-generated logic, check that assertions reflect the requirement independently instead of repeating the implementation. Keep default tests deterministic, offline, and fixture-driven.
4. Record the baseline, commands, actual results, skipped checks, and limits in the task and logbook; update the [evidence index](docs/thesis/evidence-index.md) when relevant. Distinguish **pass**, **fail**, **not run**, and **blocked**. A fixture result is not live-provider, browser, deployment, or performance evidence.

Keep inbound operational and outbound vendor OpenAPI descriptions separate. When an approved HTTP contract changes, update the relevant spec, OpenAPI description and offline contract tests before changing runtime code. Preserve stable operation IDs and check status codes, schema and security against the approved contract.

## Verify with repository tooling

Use the SDK in `global.json`. Run the affected tests first, then applicable checks from the repository root. Respect the agreed resource and dependency-fetch limits.

```sh
dotnet restore DarkVessels.sln
dotnet format DarkVessels.sln --verify-no-changes --no-restore
dotnet build DarkVessels.sln -c Release --no-restore --warnaserror
dotnet test DarkVessels.sln -c Release --no-build --no-restore \
  --filter 'Category!=PostGIS&Category!=LiveCopernicus&Category!=LiveCopernicusPreview'

# For affected client scripts, if dependency access is allowed:
npm ci --ignore-scripts
npm run test:client
```

For persistence, spatial validation, resource access, checkout, or other database-boundary changes, follow the [disposable PostGIS runbook](docs/testing/postgis-integration.md). Run tagged Infrastructure and Web tests sequentially. A skipped database test is not a pass. For operational EF changes, also run the migration snapshot check defined in [CI](.github/workflows/ci.yml).

## Feature branches and releases

Follow the [delivery routine](docs/requirements/delivery-routine.md) for each authorised slice.

- Agents may commit and push changes on a `feature/<purpose>` branch created from `develop`.
- Agents may open and merge feature PRs to `develop` without manual verification, validation or approval from the repository owner. The separate scope and safety approvals below still apply.
- Before opening the PR, verify and validate the changes against the acceptance criteria. Record test results and limitations in the task and logbook.
- Before merging, review the final diff and evidence, address blocking feedback and satisfy any repository-required reviews. An agent may perform this review. All required CI checks must pass on the current PR head, including `Continuous Integration / Verify`, container checks, Sonar analysis and the `SonarCloud Code Analysis` quality gate.
- Only the repository owner may open and merge the separate release PR from `develop` to `main`. The same gates apply. Agents must never open a PR targeting `main`, push directly to `main`, or merge into `main`. Feature branches must never go directly to `main`.

Local test results alone do not authorise a merge or deployment. Do not delete `main` or `develop`.

## Approval and safety boundaries

Proceed with reversible, in-scope edits using existing dependencies and synthetic fixtures. Stop for owner approval before changing approved scope, public contracts, authentication/authorisation behaviour, dependencies, CI/CD, deployment configuration, or shared infrastructure. Live Copernicus, secret provisioning, and Hetzner are separate owner-controlled work, not default checks. Do not reset persistent data, run destructive Git commands, or expose secrets, live personal data, or sensitive provider payloads. If a necessary check is blocked, report the smallest safe next step and leave verification open.
