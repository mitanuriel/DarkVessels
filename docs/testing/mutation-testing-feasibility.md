# DateRange mutation testing feasibility

The [QA-MUT-01 specification and reproduction steps](test-strategy.md#qa-mut-01) supersede the exploratory command. The [measured runs](../thesis/logbook.md#qa-mut-01) show that Stryker.NET 5.0.0 works with the existing .NET 10 Domain project and xUnit tests. The pilot remains an optional local diagnostic.

The [5.0.0 runner](https://github.com/stryker-mutator/stryker-net/blob/6e77a34/src/Stryker.Core/Stryker.Core/StrykerRunner.cs#L57-L69) generates candidates and analyses coverage before applying the [file filter](https://github.com/stryker-mutator/stryker-net/blob/6e77a34/src/Stryker.Core/Stryker.Core/MutantFilters/FilePatternMutantFilter.cs#L16-L35). Allow for project-wide preparation time. Interpret the result only for tested mutants in [DateRange.cs](../../src/DarkVessels.Domain/Selections/DateRange.cs). The diagnostic tests sensitivity to selected changes and cannot establish requirement completeness.
