namespace DarkVessels.Infrastructure.IntegrationTests;

public sealed class OperationalMigrationTestProfileTests
{
    [Fact]
    public void ValidateConnectionString_WhenDedicatedLoopbackMigrationDatabaseIsConfigured_AcceptsIt()
    {
        var result = OperationalMigrationTestProfile.ValidateConnectionString(
            "Host=127.0.0.1;Port=54349;Database=darkvessels_migration_test;" +
            "Username=darkvessels_test;Password=darkvessels-test-only");

        Assert.Contains("Database=darkvessels_migration_test", result, StringComparison.Ordinal);
        Assert.Contains("Port=54349", result, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Host=127.0.0.1;Port=54349;Database=darkvessels_test;Username=test")]
    [InlineData("Host=127.0.0.1;Port=54329;Database=darkvessels_migration_test;Username=test")]
    [InlineData("Host=127.0.0.1;Port=54350;Database=darkvessels_migration_test;Username=test")]
    [InlineData("Host=127.0.0.1;Database=darkvessels_migration_test;Username=test")]
    [InlineData("Host=database.internal;Port=54349;Database=darkvessels_migration_test;Username=test")]
    public void ValidateConnectionString_WhenTargetCouldBeNonMigrationOrDemoDatabase_RejectsIt(
        string connectionString)
    {
        Assert.Throws<InvalidOperationException>(() =>
            OperationalMigrationTestProfile.ValidateConnectionString(connectionString));
    }
}
