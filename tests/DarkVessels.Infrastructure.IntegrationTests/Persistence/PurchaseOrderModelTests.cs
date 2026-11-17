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

    [Fact]
    public void Investigation_HasOneRequiredResultUsingTheInvestigationIdAsItsKey()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            "Host=127.0.0.1;Database=not_used;Username=not_used;Password=not_used");

        using var database = new DataSelectionDbContext(options);
        var investigationType = Assert.IsAssignableFrom<IEntityType>(database.Model.FindEntityType(typeof(Investigation)));
        var resultType = Assert.IsAssignableFrom<IEntityType>(database.Model.FindEntityType(typeof(InvestigationResult)));
        var resultKey = Assert.IsAssignableFrom<IKey>(resultType.FindPrimaryKey());
        var resultRelationship = Assert.Single(resultType.GetForeignKeys(), relationship =>
            relationship.PrincipalEntityType.ClrType == typeof(Investigation));

        Assert.Equal([nameof(InvestigationResult.InvestigationId)], resultKey.Properties.Select(property => property.Name));
        Assert.Equal(nameof(Investigation.Result), resultRelationship.PrincipalToDependent?.Name);
        Assert.True(resultRelationship.IsRequired);
        Assert.True(resultRelationship.IsUnique);
        Assert.Equal(DeleteBehavior.Cascade, resultRelationship.DeleteBehavior);
    }

    [Fact]
    public void PurchaseOrder_HasAtMostOneSeparateOperationalReviewUsingTheOrderIdAsItsKey()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            "Host=127.0.0.1;Database=not_used;Username=not_used;Password=not_used");

        using var database = new DataSelectionDbContext(options);
        var reviewType = Assert.IsAssignableFrom<IEntityType>(database.Model.FindEntityType(typeof(OperationalReview)));
        var reviewKey = Assert.IsAssignableFrom<IKey>(reviewType.FindPrimaryKey());
        var reviewRelationship = Assert.Single(reviewType.GetForeignKeys(), relationship =>
            relationship.PrincipalEntityType.ClrType == typeof(PurchaseOrder));
        var reviewerProperty = Assert.IsAssignableFrom<IProperty>(
            reviewType.FindProperty(nameof(OperationalReview.ReviewerUserId)));
        var reviewedAtProperty = Assert.IsAssignableFrom<IProperty>(
            reviewType.FindProperty(nameof(OperationalReview.ReviewedAtUtc)));
        var statusProperty = Assert.IsAssignableFrom<IProperty>(
            reviewType.FindProperty(nameof(OperationalReview.Status)));

        Assert.Equal([nameof(OperationalReview.PurchaseOrderId)], reviewKey.Properties.Select(property => property.Name));
        Assert.Equal(nameof(PurchaseOrder.OperationalReview), reviewRelationship.PrincipalToDependent?.Name);
        Assert.True(reviewRelationship.IsRequired);
        Assert.True(reviewRelationship.IsUnique);
        Assert.Equal(DeleteBehavior.Restrict, reviewRelationship.DeleteBehavior);
        Assert.False(reviewerProperty.IsNullable);
        Assert.False(reviewedAtProperty.IsNullable);
        Assert.False(statusProperty.IsNullable);
        Assert.Equal(128, reviewerProperty.GetMaxLength());
        Assert.Equal(32, statusProperty.GetMaxLength());
    }

    [Fact]
    public void SourceSpecificFixtureFields_AreOptionalAtThePersistenceBoundary()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            "Host=127.0.0.1;Database=not_used;Username=not_used;Password=not_used");

        using var database = new DataSelectionDbContext(options);
        var selectedOfferType = Assert.Single(
            database.Model.GetEntityTypes(),
            type => type.ClrType == typeof(SelectedOfferSnapshot));
        var fixtureOutcomeProperty = Assert.IsAssignableFrom<IProperty>(
            selectedOfferType.FindProperty(nameof(SelectedOfferSnapshot.FixtureOutcomeId)));
        var resultType = Assert.IsAssignableFrom<IEntityType>(
            database.Model.FindEntityType(typeof(InvestigationResult)));
        var markerSetProperty = Assert.IsAssignableFrom<IProperty>(
            resultType.FindProperty(nameof(InvestigationResult.MarkerSetId)));

        Assert.True(fixtureOutcomeProperty.IsNullable);
        Assert.True(markerSetProperty.IsNullable);
    }
}
