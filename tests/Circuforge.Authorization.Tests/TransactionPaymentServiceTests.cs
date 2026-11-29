using backend.Data;
using backend.DTOs.Payments;
using backend.Enums;
using backend.Models.Exchange;
using backend.Models.Industries;
using backend.Models.Masters;
using backend.Models.Marketplace;
using backend.Models.Transactions;
using backend.Models.Waste;
using backend.Modules.Identity;
using backend.Services.Infrastructure;
using backend.Services.Transactions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Circuforge.Authorization.Tests;

public sealed class TransactionPaymentServiceTests
{
    [Fact]
    public async Task SellerAdministratorCanVerifyPaymentWithinTransactionTotal()
    {
        var fixture = await CreateFixture(
            PaymentStatus.Pending,
            paymentAmount: 60,
            transactionTotal: 100);

        var result = await fixture.Service.UpdatePaymentStatusAsync(
            fixture.TransactionId,
            fixture.PaymentId,
            new UpdatePaymentStatusDto { Status = PaymentStatus.Paid });

        Assert.Equal(PaymentStatus.Paid, result.Status);
    }

    [Fact]
    public async Task SellerAdministratorCannotVerifyPaymentAboveTransactionTotal()
    {
        var fixture = await CreateFixture(
            PaymentStatus.Pending,
            paymentAmount: 60,
            transactionTotal: 100,
            existingPaidAmount: 50);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => fixture.Service.UpdatePaymentStatusAsync(
                fixture.TransactionId,
                fixture.PaymentId,
                new UpdatePaymentStatusDto { Status = PaymentStatus.Paid }));

        Assert.Equal(
            PaymentStatus.Pending,
            (await fixture.Db.Payments.SingleAsync(
                payment => payment.Id == fixture.PaymentId)).Status);
    }

    [Fact]
    public async Task SellerMemberCannotVerifyPayment()
    {
        var fixture = await CreateFixture(
            PaymentStatus.Pending,
            paymentAmount: 60,
            transactionTotal: 100,
            role: AuthRoles.OrganizationMember);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => fixture.Service.UpdatePaymentStatusAsync(
                fixture.TransactionId,
                fixture.PaymentId,
                new UpdatePaymentStatusDto { Status = PaymentStatus.Paid }));
    }

    [Fact]
    public async Task PaidPaymentCannotReturnToPending()
    {
        var fixture = await CreateFixture(
            PaymentStatus.Paid,
            paymentAmount: 60,
            transactionTotal: 100);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => fixture.Service.UpdatePaymentStatusAsync(
                fixture.TransactionId,
                fixture.PaymentId,
                new UpdatePaymentStatusDto { Status = PaymentStatus.Pending }));
    }

    [Fact]
    public async Task RefundedPaymentReducesTheNetPaidAmount()
    {
        var fixture = await CreateFixture(
            PaymentStatus.Pending,
            paymentAmount: 30,
            transactionTotal: 100,
            existingPaidAmount: 50,
            paymentType: "Refund");

        await fixture.Service.UpdatePaymentStatusAsync(
            fixture.TransactionId,
            fixture.PaymentId,
            new UpdatePaymentStatusDto { Status = PaymentStatus.Refunded });

        var details = await fixture.Service.GetVisibleTransactionAsync(
            fixture.TransactionId);
        Assert.Equal(20, details.PaidAmount);
        Assert.Equal(80, details.OutstandingAmount);
    }

    private static async Task<Fixture> CreateFixture(
        PaymentStatus paymentStatus,
        decimal paymentAmount,
        decimal transactionTotal,
        decimal existingPaidAmount = 0,
        string role = AuthRoles.OrganizationAdmin,
        string paymentType = "Advance")
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        var db = new ApplicationDbContext(options);
        var sellerIndustryId = Guid.NewGuid();
        var buyerIndustryId = Guid.NewGuid();
        var sellerUserId = Guid.NewGuid();
        var sellerId = CreateIndustry(sellerIndustryId, "Seller");
        var buyerId = CreateIndustry(buyerIndustryId, "Buyer");
        var category = new WasteCategory
        {
            Id = Guid.NewGuid(),
            Name = "By-product"
        };
        var wasteType = new WasteType
        {
            Id = Guid.NewGuid(),
            WasteCategoryId = category.Id,
            WasteCategory = category,
            Name = "Recovered material"
        };
        var unit = new Unit
        {
            Id = Guid.NewGuid(),
            Code = "T",
            Name = "Tonnes"
        };
        var plant = new Plant
        {
            Id = Guid.NewGuid(),
            IndustryId = sellerIndustryId,
            Industry = sellerId,
            Name = "Seller plant",
            PlantCode = "PLT-1",
            PlantType = "Manufacturing",
            Address = "Test address",
            AnnualCapacity = 1,
            Status = "Active"
        };
        var inventory = new WasteInventory
        {
            Id = Guid.NewGuid(),
            PlantId = plant.Id,
            Plant = plant,
            WasteTypeId = wasteType.Id,
            WasteType = wasteType,
            UnitId = unit.Id,
            Unit = unit,
            InventoryCode = "INV-1",
            Classification = "Recyclable",
            Status = "Available"
        };
        var listing = new MarketplaceListing
        {
            Id = Guid.NewGuid(),
            WasteInventoryId = inventory.Id,
            WasteInventory = inventory,
            ListingCode = "LST-1",
            Title = "Recovered material",
            Description = "Test",
            Status = "Published",
            IsPublished = true
        };
        var match = new ExchangeMatch
        {
            Id = Guid.NewGuid(),
            MarketplaceListingId = listing.Id,
            MarketplaceListing = listing,
            TargetIndustryId = buyerIndustryId,
            TargetIndustry = buyerId
        };
        var proposal = new ExchangeProposal
        {
            Id = Guid.NewGuid(),
            ExchangeMatchId = match.Id,
            ExchangeMatch = match,
            SellerIndustryId = sellerIndustryId,
            SellerIndustry = sellerId,
            BuyerIndustryId = buyerIndustryId,
            BuyerIndustry = buyerId,
            PaymentTerms = "Advance",
            TransportResponsibility = "Seller",
            Status = "Accepted"
        };
        var agreement = new ExchangeAgreement
        {
            Id = Guid.NewGuid(),
            ExchangeProposalId = proposal.Id,
            ExchangeProposal = proposal,
            AgreementNumber = "AGR-1",
            ApprovedQuantity = 1,
            ApprovedPricePerUnit = transactionTotal,
            ContractValue = transactionTotal,
            Status = "Active"
        };
        var transaction = new Transaction
        {
            Id = Guid.NewGuid(),
            ExchangeAgreementId = agreement.Id,
            ExchangeAgreement = agreement,
            TransactionNumber = "TXN-1",
            SellerIndustryId = sellerIndustryId,
            SellerIndustry = sellerId,
            BuyerIndustryId = buyerIndustryId,
            BuyerIndustry = buyerId,
            Quantity = 1,
            PricePerUnit = transactionTotal,
            TotalAmount = transactionTotal,
            PaymentTerms = "Advance",
            TransportResponsibility = "Seller"
        };
        var payment = CreatePayment(
            transaction.Id,
            paymentAmount,
            paymentStatus,
            "PAY-1",
            paymentType);

        db.AddRange(
            sellerId,
            buyerId,
            category,
            wasteType,
            unit,
            plant,
            inventory,
            listing,
            match,
            proposal,
            agreement,
            transaction,
            payment);
        if (existingPaidAmount > 0)
        {
            db.Payments.Add(CreatePayment(
                transaction.Id,
                existingPaidAmount,
                PaymentStatus.Paid,
                "PAY-2"));
        }
        await db.SaveChangesAsync();

        return new Fixture(
            db,
            new TransactionService(
                db,
                new TestCurrentUser(sellerUserId, sellerIndustryId, role),
                new TestClock()),
            transaction.Id,
            payment.Id);
    }

    private static Industry CreateIndustry(Guid id, string name)
    {
        var sector = new Sector
        {
            Id = Guid.NewGuid(),
            Name = "Manufacturing"
        };
        return new Industry
        {
            Id = id,
            CompanyName = name,
            RegistrationId = $"IND-{name}",
            GSTIN = $"{name}-GST",
            CIN = $"{name}-CIN",
            Email = $"{name.ToLowerInvariant()}@example.test",
            Phone = "12345678",
            RegisteredAddress = "Test address",
            SectorId = sector.Id,
            Sector = sector,
            Status = "Active"
        };
    }

    private static Payment CreatePayment(
        Guid transactionId,
        decimal amount,
        PaymentStatus status,
        string reference,
        string paymentType = "Advance") =>
        new()
        {
            Id = Guid.NewGuid(),
            TransactionId = transactionId,
            PaymentReference = reference,
            Amount = amount,
            PaymentDate = new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc),
            PaymentMethod = "Bank transfer",
            PaymentType = paymentType,
            Status = status
        };

    private sealed record Fixture(
        ApplicationDbContext Db,
        TransactionService Service,
        Guid TransactionId,
        Guid PaymentId);

    private sealed class TestCurrentUser(
        Guid userId,
        Guid industryId,
        string role) : ICurrentUserService
    {
        public bool IsAuthenticated => true;
        public Guid UserId => userId;
        public string Email => "admin@example.test";
        public string Role => role;
        public Guid? IndustryId => industryId;
    }

    private sealed class TestClock : IDateTimeProvider
    {
        public DateTime UtcNow =>
            new(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc);
    }
}
