using backend.Data;
using backend.Enums;
using backend.Models.Exchange;
using backend.Models.Industries;
using backend.Models.Marketplace;
using backend.Models.Masters;
using backend.Models.Transactions;
using backend.Models.Waste;
using backend.Services.Government;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Circuforge.Authorization.Tests;

public sealed class GovernmentDashboardServiceTests
{
    [Fact]
    public async Task State_circularity_uses_completed_quantity_over_generated_quantity()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new ApplicationDbContext(options);
        var location = new Location
        {
            State = "Maharashtra",
            City = "Pune"
        };
        var seller = new Industry
        {
            CompanyName = "Seller",
            RegistrationId = "SELLER-001"
        };
        var buyer = new Industry
        {
            CompanyName = "Buyer",
            RegistrationId = "BUYER-001"
        };
        var plant = new Plant
        {
            Industry = seller,
            Name = "Source plant",
            PlantCode = "PLANT-001",
            PlantType = "Manufacturing",
            Address = "Pune",
            Location = location,
            Status = "Active"
        };
        var inventory = new WasteInventory
        {
            Plant = plant,
            WasteTypeId = Guid.NewGuid(),
            UnitId = Guid.NewGuid(),
            InventoryCode = "INVENTORY-001",
            Quantity = 80,
            Classification = "Recyclable",
            Status = "Available"
        };
        var listing = new MarketplaceListing
        {
            WasteInventory = inventory,
            ListingCode = "LISTING-001",
            Title = "Recyclable material",
            Description = "Material",
            AvailableQuantity = 80,
            Status = "Sold",
            IsPublished = true
        };
        var match = new ExchangeMatch
        {
            MarketplaceListing = listing,
            TargetIndustry = buyer,
            RecommendationReason = "Compatible"
        };
        var proposal = new ExchangeProposal
        {
            ExchangeMatch = match,
            SellerIndustry = seller,
            BuyerIndustry = buyer,
            PaymentTerms = "Net 30",
            TransportResponsibility = "Buyer Arranged"
        };
        var agreement = new ExchangeAgreement
        {
            ExchangeProposal = proposal,
            AgreementNumber = "AGR-001",
            Status = "Active"
        };
        var transaction = new Transaction
        {
            ExchangeAgreement = agreement,
            SellerIndustry = seller,
            BuyerIndustry = buyer,
            TransactionNumber = "TXN-001",
            Quantity = 20,
            PricePerUnit = 5,
            TotalAmount = 100,
            PaymentTerms = "Net 30",
            TransportResponsibility = "Buyer Arranged",
            Status = TransactionStatus.Completed
        };
        await db.Transactions.AddAsync(transaction);
        await db.SaveChangesAsync();

        var response = await new GovernmentDashboardService(
            db,
            new TestGovernmentAccessGuard()).GetDashboardAsync();

        var state = Assert.Single(response.StateCircularity);
        Assert.Equal("MAHARASHTRA", state.StateCode);
        Assert.Equal("Maharashtra", state.StateName);
        Assert.Equal(25m, state.CircularityScore);
    }

    private sealed class TestGovernmentAccessGuard : IGovernmentAccessGuard
    {
        public Guid RequireGovernmentUser() => Guid.NewGuid();
    }
}
