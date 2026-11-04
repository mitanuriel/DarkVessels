using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DarkVessels.Infrastructure.IntegrationTests.Persistence;

public sealed class DataSelectionModelTests
{
    [Fact]
    public void RequestedCollections_IsMappedToARequiredPostgresTextArray()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            "Host=127.0.0.1;Database=not_used;Username=not_used;Password=not_used");

        using var database = new DataSelectionDbContext(options);
        var entityType = database.Model.FindEntityType(typeof(PersistedDataSelection));
        var property = Assert.IsAssignableFrom<IProperty>(
            entityType?.FindProperty(nameof(PersistedDataSelection.RequestedCollections)));

        Assert.Equal("text[]", property.GetColumnType());
        Assert.False(property.IsNullable);
    }

    [Fact]
    public void SourceMode_IsMappedToARequiredBoundedValue()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            "Host=127.0.0.1;Database=not_used;Username=not_used;Password=not_used");

        using var database = new DataSelectionDbContext(options);
        var entityType = database.Model.FindEntityType(typeof(PersistedDataSelection));
        var property = Assert.IsAssignableFrom<IProperty>(
            entityType?.FindProperty(nameof(PersistedDataSelection.SourceMode)));

        Assert.False(property.IsNullable);
        Assert.Equal(32, property.GetMaxLength());
    }
}
