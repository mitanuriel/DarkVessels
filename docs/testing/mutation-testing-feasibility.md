# Mutation testing feasibility (proposed)

**Status:** Research only. No tool was installed; no mutation run, timing, or score was measured.

## Fit and scope

At integrated baseline `99664cc`, the application and xUnit Domain test project target `net10.0`; that test project has one project reference, `DarkVessels.Domain`. `global.json` selects .NET SDK `10.0.402`; the iMac had that SDK and .NET runtime `10.0.13`. No Stryker entry was present in the tool manifest or global tools. [Stryker.NET 5.0.0](https://packages.nuget.org/packages/dotnet-stryker/5.0.0) requires [.NET 10 at runtime](https://stryker-mutator.io/docs/stryker-net/migration-guide/), so it is a candidate, not an exercised compatibility result.

Start with [`DateRange.cs`](../../src/DarkVessels.Domain/Selections/DateRange.cs) and the existing Domain suite. `DateRangeTests` cover reversed dates, exact and exceeded 31-day inclusive limits, and invalid configured limits. Trace to `FR-02`, `US-01` AC2, `US-02` AC1, `AT-SEL-02`/`AT-SEL-03`, and `QR-03`/`QR-07`. This unit pilot does not test the wider no-search/no-persistence acceptance path. Product behaviour is unchanged; the diagnostic pilot belongs in technical planning and `QA-MUT-01`, not in product requirements. No workflow changes or quality gate are proposed.

## Proposed repeatable run

Use an isolated clean worktree and a separately approved, pinned Stryker.NET tool restore. Keep it separate from the repository’s default tool restore and CI. After restoring dependencies, run in `tests/DarkVessels.Domain.Tests`:

```sh
dotnet test --configuration Release --no-restore
dotnet stryker --test-runner vstest --concurrency 1 --mutate '**/DateRange.cs' --reporter json --reporter html
```

[Operating modes](https://stryker-mutator.io/docs/stryker-net/operating-modes/) · [Configuration](https://stryker-mutator.io/docs/stryker-net/configuration/) · [Reporters](https://stryker-mutator.io/docs/stryker-net/reporters/).

Allow sufficient scratch space before the run and stop after 10 minutes; record a timeout as a limitation, not a score. Use no runtime provider, PostGIS, Docker, real credentials, or remote dashboard. Accept the pilot evidence only with a passing baseline, a report containing at least one valid mutant and listing only `DateRange.cs`, and a recorded commit, tool/SDK versions, wall time, and counts by status. Retain reports locally and summarize verified results in the thesis logbook/evidence index. Keep the break threshold at the default zero; do not make a score a merge criterion.

## How to interpret results

Review the most relevant survivor or document that none was actionable. If it violates the specification, write the smallest spec-derived assertion, prove it fails for the mutated behaviour and passes against unchanged production, then repeat the exact run. Record equivalent or ambiguous mutants rather than chasing a score. This checks how well selected tests detect selected code changes, not whether requirements are correct, coverage is complete, or AI output is free of hallucinations. Human review of requirements and test assertions remains necessary.
