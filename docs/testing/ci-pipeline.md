# DarkVessels — Continuous-Integration Verification Profile

**Status:** Owner-approved early quality gate; hosted result pending the first pull request run\
**Tasks:** `CI-01`; optional `SON-01`\
**Purpose:** Keep the existing test-first feedback loop enforceable in every pull request without turning incomplete browser, deployment, live-provider, or performance work into a false passing claim.

**Related documents:** [technical plan](../requirements/plan.md) · [task backlog](../requirements/tasks.md) · [test strategy](test-strategy.md) · [local PostGIS profile](postgis-integration.md) · [thesis evidence logbook](../thesis/logbook.md)

## Trigger and branch policy

[`ci.yml`](../../.github/workflows/ci.yml) runs on pull requests to `develop` or `main`, pushes to those two integration/release branches, and deliberate manual dispatches. A feature branch receives its hosted verification when its pull request opens or updates, rather than once for its push and again for the same pull request. Each pull-request revision therefore has one core CI run and one separate SonarQube Cloud analysis; a merge to `develop` or `main` deliberately re-verifies the resulting branch commit. The job has read-only repository permission, serialises superseded runs for the same pull request or branch, and publishes its TRX and OpenCover files for 14 days.

After the first successful hosted run, make `Continuous Integration / Verify` a required status check for both protected branches. Feature branches should target `develop`; only a release pull request may move the verified `develop` state to `main`.

## Verification contract

| CI step | What it proves | Source / isolation |
| --- | --- | --- |
| Restore the SDK from `global.json` | The declared .NET SDK can resolve the solution dependencies. | Public package restore only. |
| `dotnet format --verify-no-changes` | C# formatting has not drifted from repository conventions. | No code mutation. |
| Release build with `--warnaserror` | Production and test code compiles without warnings. | No runtime dependency. |
| Domain, fixture-infrastructure, and fixture-web suites | The fast default regression stays green and fixture-first. | No Docker, credentials, or live provider. |
| Disposable PostGIS profile and tagged Infrastructure/Web suites | Real spatial mapping, persistence, access, checkout, and HTTP boundaries keep working. | The loopback-only `compose.test.yml` database; test assemblies run sequentially. |
| TRX/OpenCover artifact | A failed or passed run remains inspectable as CI evidence. | Contains no live credential or deployment configuration. |

The PostGIS password is the existing, committed disposable test-harness value. It only addresses `127.0.0.1:54329` and `darkvessels_test`; it is not a user, deployment, or Copernicus secret.

## Explicit exclusions

This workflow deliberately does **not** run browser tests (no meaningful fixture browser suite exists yet), live Copernicus checks, deployment, image publishing, Hetzner actions, or performance measurements. Their acceptance artefacts and explicit controlled triggers must be added before they become CI gates. A passing run therefore validates the implemented test layers, not Phase 2 completion, Phase 3 completion, or production readiness.

## Optional SonarQube Cloud analysis

[`sonarqube-cloud.yml`](../../.github/workflows/sonarqube-cloud.yml) uses SonarScanner for .NET to analyse a full-history checkout, compile the solution, collect OpenCover from the default offline test suites, and verify that at least one OpenCover report exists before upload. SonarQube Cloud publishes the authoritative `SonarCloud Code Analysis` quality-gate check to GitHub; the scanner job deliberately does not poll for the same result after upload. It runs automatically for trusted pull requests and for pushes to `develop` or `main` only after all of these GitHub Actions values exist:

- Secret: `SONAR_TOKEN`
- Repository variable: `SONAR_PROJECT_KEY`
- Repository variable: `SONAR_ORGANIZATION`

Create the SonarQube Cloud project and use the exact organisation/project identifiers supplied by its setup screen; do not commit a token or guessed project key. A fork pull request still receives the normal credential-free CI result, while the Sonar job is skipped because GitHub does not expose repository secrets to forks. Before requiring the Sonar status in branch protection, inspect one successful analysis, confirm the OpenCover import appears in its scanner log/dashboard, and review its quality-gate settings. Until then, the mandatory quality gate is `Continuous Integration / Verify`.
