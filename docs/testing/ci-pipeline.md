# DarkVessels — Continuous-Integration Verification Profile

**Status:** Owner-approved early quality gate; hosted Verify/Sonar results first passed on 11 November 2026 and the independent container job passed locally and on PR `#39` on 16 November; branch protection awaits an owner account/repository decision\
**Tasks:** `CI-01`; `SON-01` complete\
**Purpose:** Keep the existing test-first feedback loop and local deployment shape verifiable in every pull request without turning incomplete browser, remote deployment, live-provider, or performance work into a false passing claim.

**Related documents:** [technical plan](../../specs/active/plan.md) · [task backlog](../../specs/active/tasks.md) · [test strategy](test-strategy.md) · [local PostGIS profile](postgis-integration.md) · [containerized runtime](../architecture/containerized-runtime.md) · [thesis evidence logbook](../thesis/logbook.md)

## Trigger and branch policy

**Choose the branch deliberately.** A pull request or manual CI run on `develop` verifies without deploying. Once [CD](../../.github/workflows/cd.yml) is on `main`, successful CI on the current `main` push or manual dispatch triggers a separate workflow that can publish images and upgrade the VM. Follow the [release procedure](../deployment/release.md#release-procedure) before starting or repeating a main run.

Run [`ci.yml`](../../.github/workflows/ci.yml) for pull requests targeting `develop` or `main`, pushes to `main` and manual dispatches. A push to `develop` must skip Verify, Hadolint and Containerize while retaining SonarQube Cloud branch analysis. If a release PR is open, updating its head can still trigger a separate PR run. The job has read-only repository permission, serialises superseded runs for the same pull request or branch, and publishes its TRX and OpenCover files for 14 days.

The first hosted push and pull-request CI runs passed on 11 November 2026; the SonarQube Cloud scanner and its `SonarCloud Code Analysis` quality gate also passed. Configure `Continuous Integration / Verify` and `SonarCloud Code Analysis` as required status checks for both protected branches before treating the process as enforced. Feature branches target `develop`; only a release pull request may move verified `develop` to `main`. See the [delivery routine](../requirements/delivery-routine.md).

## Enforcement constraint

On 11 November 2026, a read-only GitHub branch-protection request for this private repository returned `403` with the platform message that branch protection requires GitHub Pro or a public repository. No repository setting was changed. The workflow therefore remains an owner-approved manual rule until the owner makes an account/repository-visibility decision; passing CI and Sonar checks must still be reviewed before every merge.

## Verification contract

| CI step | What it proves | Source / isolation |
| --- | --- | --- |
| Locked Node client-map contract test | The deterministic read-only Leaflet bootstrap and the result/selection-map safe-rendering and fallback paths execute with trusted narrow data. | Node VM with fake DOM/Leaflet objects; no browser, tile fetch, credential, or external service. |
| Restore the SDK from `global.json` | The declared .NET SDK can resolve the solution dependencies. | Public package restore only. |
| Restore the repository-local EF tool and verify the migration snapshot after build | The current operational model has no unrecorded schema change beyond the checked-in migrations. | Design-time context uses an intentionally unusable loopback placeholder and makes no database connection. |
| `dotnet format --verify-no-changes` | Checks C# formatting and fixable diagnostics at warning severity or higher, including [IDE0059](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0059) for unnecessary assignments configured in `.editorconfig`. | No code mutation. |
| Release build with `--warnaserror` | Production and test code, including the separate Worker and Migrator executables, compiles without warnings. | No runtime dependency. |
| Domain, fixture-infrastructure, and fixture-web suites | The fast default regression stays green and fixture-first, including the hosted-worker and safe health-check seams. | No Docker, credentials, or live provider. |
| Disposable PostGIS profile and tagged Infrastructure/Web suites | Real spatial mapping, persistence, access, checkout, worker-heartbeat, HTTP readiness, and operational migration/adoption boundaries keep working. | The loopback-only `compose.test.yml` ordinary and separately named migration databases; test assemblies run sequentially. |
| Core CI TRX/OpenCover artifact | A failed or passed core run remains inspectable as .NET test evidence. | Contains no live credential or deployment configuration. |
| Sonar OpenCover/LCOV/Cobertura artifact | A failed or passed Sonar run retains the imported .NET, client-map and Python coverage evidence. | Contains no live credential or deployment configuration. |
| Dockerfile lint | Run [Hadolint 2.16.1](https://github.com/hadolint/hadolint/releases/tag/v2.16.1) with `hadolint --failure-threshold warning Dockerfile docker/postgis/Dockerfile`. | Independent `Hadolint` job. Verify the Linux binary against the pinned SHA-256. Report informational findings and fail on warnings or errors. Fix warnings, errors and any material issue found in informational output immediately, then rerun both files. If a fix requires broader changes, document the risk and hold the merge for resolution. |
| Compose resolution and separated image build | The checked-in Web, Worker, Migrator, and PostGIS topology resolves from documented non-secret configuration and can be built from source. | Independent `Containerize` job; fixture policy only. |
| Runtime image gate | Web, Worker, and Migrator remain below explicit size ceilings, declare a non-root user, and contain no .NET SDK; the PostGIS wrapper also declares its non-root `postgres` runtime user. | Local Docker image inspection; no container mutation or external provider. |
| Fresh database, explicit migration, and health smoke | The Migrator can prepare a new isolated database before separate Web/Worker startup, and the published Web endpoint reports live and ready. | Fresh named Compose project and volumes removed in the job's unconditional teardown. |

The PostGIS password is the existing, committed disposable test-harness value. It addresses only the loopback test services: `darkvessels_test` on `54329` and `darkvessels_migration_test` on `54349`. It is not a user, deployment, or Copernicus secret.

## Explicit exclusions

The CI jobs exclude browser tests, live Copernicus checks, image publication, remote deployment, backup and restore, and performance measurements. Check the separate CD run for delivery and deployment results. The local Compose smoke is predeployment evidence only. The Node client-map unit test executes scripts against fakes; it is not browser rendering, tile availability, keyboard, assistive-technology, or end-to-end evidence. The missing acceptance artefacts and explicit controlled triggers must be added before those activities become CI/CD gates. A passing run therefore validates the implemented test layers and local container contract, not Phase 2 completion, Phase 3 completion, a deployed environment, or production readiness.

## SonarQube Cloud analysis

[`sonarqube-cloud.yml`](../../.github/workflows/sonarqube-cloud.yml) uses SonarScanner for .NET to analyse a full-history checkout, compile the solution, collect OpenCover from both the default offline suites and the explicit real-PostGIS Infrastructure/Web categories, and verify that coverage reports exist before upload. It also restores the locked Node tooling with lifecycle scripts disabled, executes the deterministic client-map test, and imports its LCOV report for the three read-only map scripts. The scanner uses the same disposable loopback-only PostGIS profile and teardown discipline as core CI; it does not enable live-provider mode or use a deployment credential. This keeps the quality gate's new-code coverage aligned with the implemented test layers rather than treating database-covered or client-script code as untested. SonarQube Cloud publishes the authoritative `SonarCloud Code Analysis` quality-gate check to GitHub; the scanner job deliberately does not poll for the same result after upload. It runs automatically for trusted pull requests and for pushes to `develop` or `main` only after all of these GitHub Actions values exist:

- Secret: `SONAR_TOKEN`
- Repository variable: `SONAR_PROJECT_KEY`
- Repository variable: `SONAR_ORGANIZATION`

The [Python tests](../../tests/python/test_date_range_mutation.py) use temporary reports and simulated processes. Run `python3 -B -m unittest discover -s tests/python -v` from the repository root. The Sonar job uses Python 3.13 and coverage.py 7.13.4 in a temporary virtual environment. It imports `TestResults/python/coverage.xml` through `sonar.python.coverage.reportPaths`. The [mutation pilot](test-strategy.md#qa-mut-01) remains local and optional. CI neither installs Stryker nor evaluates a mutation score.

The client LCOV report is written by `c8` and its `SF:` paths are normalised to absolute checkout paths by [`normalise-lcov-paths.mjs`](../../tests/client/normalise-lcov-paths.mjs). In this multi-project .NET solution, [`DarkVessels.Web.csproj`](../../src/DarkVessels.Web/DarkVessels.Web.csproj) owns `sonar.javascript.lcov.reportPaths`, so the Web module resolves the report against the same module that owns the static scripts. Do not move that setting back to the global scanner command or replace it with a coverage exclusion: an earlier PR run found the file but could not resolve its paths. `npm ci --ignore-scripts` is intentional because this locked test tooling has no install-time build requirement.

The first trusted PR analysis passed on 11 November 2026. PR `#16` subsequently verified the complete client-coverage import repair: the scanner reported no unresolved LCOV path, and the published quality gate passed with `91.4%` coverage and `0.0%` duplication on new code. Do not commit a token or guessed project key. A fork pull request still receives the normal credential-free CI result, while the Sonar job is skipped because GitHub does not expose repository secrets to forks. Configure the observed `SonarCloud Code Analysis` result as a required branch-protection check together with CI. The scanner workflow does not wait for the gate: GitHub receives the published Sonar quality-gate result as the canonical check.

## SEC-SCA-01

Verify runs `bash tests/dependency-audit.sh` offline and `bash scripts/audit-nuget.sh` as its solution restore. All NuGet advisory severities block, including transitive findings. The solution target reports audited and total projects. Missing or partial counts fail. NU1900 and NU1905 retry once, then exit 2 for incomplete evidence. The npm lockfile check runs separately with `npm audit --include=dev --audit-level=high --ignore-scripts`. High and critical findings or registry failures block. Moderate findings require review.

After release to main, select **Actions → Dependency audit → Run workflow** or wait for Monday at 07:17 UTC. The [workflow](../../.github/workflows/dependency-audit.yml) checks the current develop and main commits separately without deployment credentials. Review each run's revision, sources, counts and findings. Triage failures on the affected branch and route fixes through a feature PR into develop. A failed scheduled run does not revoke earlier merges.

Dependabot alerts monitor main separately. No automatic fix PRs or exceptions are configured. Any exception requires an owner-reviewed change identifying advisory, package/version, rationale, mitigation, expiry and retest. Never treat missing data as a pass. Review CDN Leaflet 1.9.4 and its integrity hashes separately. Images, build tools outside the manifests and runtime exploitability remain outside this check.

## SEC-SCA-02

GitHub reads [Dependabot configuration](../../.github/dependabot.yml) from main after release. Dependabot Updates checks develop on Mondays at 09:00 Europe/Copenhagen. It can also check on configuration changes. Each ecosystem allows two open version-update PRs into develop. Related NuGet data, PostgreSQL and test packages have separate groups. Client tools and Actions each have their own group. Review semantic major upgrades separately. Keep manual merge review and existing gates.

This runs independently of the Monday dependency audit. Dependabot alerts still cover main. Handle urgent findings promptly through the normal feature process.

Before relying on bot PRs, the owner must configure a project-scoped SONAR_TOKEN in repository Dependabot secrets. [GitHub isolates these secrets](https://docs.github.com/en/code-security/reference/supply-chain-security/dependabot-on-actions) from Actions secrets. On the first update, verify the run in Actions, the develop base, package scope and normal CI and Sonar results. Leave failed PRs unmerged. Record any missing permissions without exposing credentials or bypassing verification.

## SEC-SCA-03

For client coverage, use Node 20.19 or later in the CI Node 20 line, or another version supported by c8 12 (`^22.12.0 || >=23`). Node 18 cannot run this coverage toolchain. Run `npm ci --ignore-scripts --engine-strict`, `npm run test:client` and `npm run test:client:coverage` from the repository root.

The temporary npm overrides under test-exclude pin glob 14.0.9 and minimatch 11.0.18 beyond its declared major ranges. Review both pins when updating c8 or test-exclude. Remove each when the upstream ranges allow a patched dependency, regenerate the lockfile and check `npm ls glob minimatch` and `npm audit --include=dev --audit-level=low`. Compare the six LCOV records before and after in the same checkout on the same Node version, then verify the hosted Sonar import and quality gate.
