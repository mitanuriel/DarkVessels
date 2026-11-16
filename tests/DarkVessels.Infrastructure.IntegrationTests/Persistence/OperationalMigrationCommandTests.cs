using DarkVessels.Migrator;

namespace DarkVessels.Infrastructure.IntegrationTests.Persistence;

public sealed class OperationalMigrationCommandTests
{
    [Fact]
    public async Task RunAsync_WhenArgumentIsUnknown_RejectsBeforeDatabaseAccess()
    {
        var exitCode = await OperationalMigrationCommand.RunAsync(["--unexpected"]);

        Assert.Equal(2, exitCode);
    }

    [Fact]
    public async Task RunAsync_WhenKnownAndUnknownArgumentsAreMixed_RejectsBeforeDatabaseAccess()
    {
        var exitCode = await OperationalMigrationCommand.RunAsync(
            ["--adopt-legacy-baseline", "--unexpected"]);

        Assert.Equal(2, exitCode);
    }
}
