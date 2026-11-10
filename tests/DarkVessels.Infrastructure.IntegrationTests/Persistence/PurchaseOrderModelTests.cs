using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DarkVessels.Infrastructure.IntegrationTests.Persistence;

public sealed class PurchaseOrderModelTests
{
    [Fact]
    public void PurchaseOrder_HasUniqueConfirmationAndOneRequiredLinkedInvestigation()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            "Host=127.0.0.1;Database=not_used;Username=not_used;Password=not_used");

        using var database = new DataSelectionDbContext(options);
        var orderType = Assert.IsAssignableFrom<IEntityType>(database.Model.FindEntityType(typeof(PurchaseOrder)));
        var confirmationProperty = Assert.IsAssignableFrom<IProperty>(
            orderType.FindProperty(nameof(PurchaseOrder.CheckoutConfirmationId)));
        var confirmationIndex = Assert.Single(orderType.GetIndexes(), index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual([nameof(PurchaseOrder.CheckoutConfirmationId)]));
        var investigationType = Assert.IsAssignableFrom<IEntityType>(database.Model.FindEntityType(typeof(Investigation)));
        var orderIdProperty = Assert.IsAssignableFrom<IProperty>(
            investigationType.FindProperty(nameof(Investigation.PurchaseOrderId)));
        var orderIndex = Assert.Single(investigationType.GetIndexes(), index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual([nameof(Investigation.PurchaseOrderId)]));
        var orderRelationship = Assert.Single(investigationType.GetForeignKeys(), relationship =>
            relationship.PrincipalEntityType.ClrType == typeof(PurchaseOrder));

        Assert.False(confirmationProperty.IsNullable);
        Assert.True(confirmationIndex.IsUnique);
        Assert.False(orderIdProperty.IsNullable);
        Assert.True(orderIndex.IsUnique);
        Assert.True(orderRelationship.IsRequired);
        Assert.True(orderRelationship.IsUnique);
    }
}
