using backend.Data;
using backend.Models.Industries;
using backend.Models.Marketplace;
using backend.Models.Waste;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace Circuforge.Authorization.Tests;

public sealed class BackendModelConfigurationTests
{
    [Fact]
    public void Listing_inventory_and_favorite_identifiers_are_unique()
    {
        using var db = CreateNpgsqlContext();
        var model = db.Model;

        AssertUniqueIndex<MarketplaceListing>(model, nameof(MarketplaceListing.ListingCode));
        AssertUniqueIndex<WasteInventory>(model, nameof(WasteInventory.InventoryCode));
        AssertUniqueIndex<FavoriteListing>(
            model,
            nameof(FavoriteListing.UserId),
            nameof(FavoriteListing.MarketplaceListingId));
    }

    [Fact]
    public void Waste_inventory_version_is_a_store_generated_concurrency_token()
    {
        using var db = CreateNpgsqlContext();
        var version = db.Model.FindEntityType(typeof(WasteInventory))!
            .FindProperty(nameof(WasteInventory.Version))!;

        Assert.True(version.IsConcurrencyToken);
        Assert.Equal(ValueGenerated.OnAddOrUpdate, version.ValueGenerated);
    }

    [Fact]
    public void Marketplace_listing_version_is_a_store_generated_concurrency_token()
    {
        using var db = CreateNpgsqlContext();
        var version = db.Model.FindEntityType(typeof(MarketplaceListing))!
            .FindProperty(nameof(MarketplaceListing.Version))!;

        Assert.True(version.IsConcurrencyToken);
        Assert.Equal(ValueGenerated.OnAddOrUpdate, version.ValueGenerated);
    }

    [Fact]
    public void Transaction_version_is_a_store_generated_concurrency_token()
    {
        using var db = CreateNpgsqlContext();
        var version = db.Model.FindEntityType(
                typeof(backend.Models.Transactions.Transaction))!
            .FindProperty(nameof(backend.Models.Transactions.Transaction.Version))!;

        Assert.True(version.IsConcurrencyToken);
        Assert.Equal(ValueGenerated.OnAddOrUpdate, version.ValueGenerated);
    }

    [Fact]
    public void Payment_reference_is_unique_for_active_rows()
    {
        using var db = CreateNpgsqlContext();
        var index = db.Model.FindEntityType(
                typeof(backend.Models.Transactions.Payment))!
            .GetIndexes()
            .Single(candidate => candidate.Properties
                .Select(property => property.Name)
                .SequenceEqual(new[] { "PaymentReference" }));

        Assert.True(index.IsUnique);
        Assert.Equal("\"IsDeleted\" = false", index.GetFilter());
    }

    [Fact]
    public void Plant_location_relationship_is_optional()
    {
        using var db = CreateNpgsqlContext();
        var relationship = db.Model.FindEntityType(typeof(Plant))!
            .GetForeignKeys()
            .Single(key => key.Properties.Any(
                property => property.Name == nameof(Plant.LocationId)));

        Assert.False(relationship.IsRequired);
    }

    [Fact]
    public void Date_time_provider_returns_utc_time()
    {
        Assert.Equal(DateTimeKind.Utc, new DateTimeProvider().UtcNow.Kind);
    }

    private static ApplicationDbContext CreateNpgsqlContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql("Host=localhost;Database=model-tests;Username=test;Password=test")
            .Options;
        return new ApplicationDbContext(options);
    }

    private static void AssertUniqueIndex<TEntity>(
        IModel model,
        params string[] propertyNames)
    {
        var matchingIndex = model.FindEntityType(typeof(TEntity))!
            .GetIndexes()
            .Single(index => index.Properties
                .Select(property => property.Name)
                .SequenceEqual(propertyNames));

        Assert.True(matchingIndex.IsUnique);
    }
}
