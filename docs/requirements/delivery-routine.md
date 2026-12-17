# DarkVessels — Test-First Delivery Routine

**Status:** Mandatory owner-approved working routine from 11 November 2026\
**Applies to:** Every planning, production-code, test, quality, and operational slice\
**Purpose:** Turn the test-first plan, GitFlow branches, CI evidence, and release discipline into one repeatable way of completing work without treating a green pipeline as a substitute for an acceptance result.

**Related documents:** [product specification](../../specs/active/specs.md) · [technical plan](../../specs/active/plan.md) · [task backlog](../../specs/active/tasks.md) · [test strategy](../testing/test-strategy.md) · [CI verification profile](../testing/ci-pipeline.md) · [thesis evidence logbook](../thesis/logbook.md)

## The routine for one task or vertical slice

1. **Confirm readiness.** Start from a task/acceptance-scenario link, its fixtures and limits, the intended test layer, and its security/source-policy constraints. Do not start work whose required behaviour or evidence is unknown.
2. **Synchronise and branch.** Update local `develop`, then create one short-lived `feature/<purpose>` branch. A branch contains one coherent slice; it is never created from `main` for ordinary feature work.
3. **Make the test red.** Add or extend the smallest relevant automated test before production code. Link it to the applicable `AT-*`, `US-*`, `FR-*`, or `QR-*` identifier where practical. A red/compile-red state is recorded when it is meaningful evidence, not manufactured for ceremony.
4. **Make it green and refactor.** Implement only the behaviour needed to pass, then improve the code while all relevant tests remain green. Default work stays fixture-first and offline; live Copernicus remains an explicit controlled check.
5. **Verify locally.** Run formatting, a Release build with warnings as errors, and the affected default tests. Run the disposable PostGIS categories sequentially whenever persistence, spatial validation, resource access, checkout, or another real-database boundary changes. Do not treat an explicitly skipped PostGIS test as that boundary having passed.
6. **Record factual evidence.** Update the task status, traceability where needed, and the logbook/evidence index with commands, observed results, limitations, and safe artefact links. Never record a planned action, an assumed cloud result, or a secret as an observation.
7. **Commit and push.** Create small, descriptive commits on the feature branch and push them. Feature branches do not run a duplicate push CI job; opening or updating the pull request provides the shared hosted feedback. Resolve a red result before merging.
8. **Open one pull request to `develop`.** Open the PR only after local verification and validation against the applicable acceptance criteria are complete and documented. The PR describes the scope, relevant tests, limitations, and documentation changes. A feature branch must never be merged separately into both `develop` and `main`. Inspect the pull-request results: `Continuous Integration / Verify` must pass, and `SonarCloud Code Analysis` must report a passed quality gate. Branch protection makes this rule platform-enforced; until then, it remains a mandatory manual rule.
9. **Merge only verified work.** Agents may open and merge feature PRs to `develop` without manual verification, validation or approval from the repository owner. The agent reviews the final diff and documented task evidence, resolves blocking feedback and confirms all required checks and repository-required reviews pass for the current PR head before merging. Existing scope and safety approvals still apply. Delete the merged feature branch when no longer needed.
10. **Release deliberately.** Release only through a PR from `develop` to `main`. Only the repository owner may open this PR and merge it after the same verification gates pass. Agents must never open PRs targeting `main`, push directly to `main`, or merge into `main`. A `main` merge means a verified release candidate and does not itself deploy, publish an image, contact Copernicus, or alter Hetzner.

## Current enforcement and limits

CI and SonarQube Cloud run on pull requests targeting `develop` or `main` and on pushes to `main`. Only SonarQube Cloud runs on the `develop` push event. Both workflows retain manual dispatch. The first hosted CI and quality-gate runs passed on 11 November 2026. A read-only branch-protection check found that the current private-repository plan requires GitHub Pro or a public repository to enable branch protection, so the remaining enforcement step is an owner account/repository decision. Until that decision is made and protection can be enabled, steps 8–10 are a mandatory manual rule rather than a platform-enforced block.

The routine evolves only when a new test layer exists and is documented. Browser, live-provider, deployment, performance, and security checks must not be claimed or required merely because the pipeline is green. Add them to the routine and CI only with their bounded test artefacts, safe configuration, and observed evidence.
