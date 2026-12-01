using backend.Data;
using backend.Data.Seed;
using backend.Enums;
using backend.Models.Compliance;
using backend.Models.Industries;
using backend.Models.Identity;
using backend.Models.Masters;
using backend.Modules.Identity;
using backend.Services.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Circuforge.Backend.Tests;

public sealed class MockDataSeederTests
{
    [Fact]
    public async Task Compliance_review_persists_reviewer_user_id_as_foreign_key()
    {
        await using var connection =
            new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var dbContext = new ApplicationDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var sector = new Sector
        {
            Id = Guid.NewGuid(),
            Name = "Review FK test"
        };
        var industry = new Industry
        {
            Id = Guid.NewGuid(),
            CompanyName = "Review FK test industry",
            RegistrationId = "REVIEW-FK-TEST",
            GSTIN = "REVIEW-FK-GST",
            CIN = "REVIEW-FK-CIN",
            Email = "review-fk@example.test",
            Phone = "1000000000",
            SectorId = sector.Id,
            Sector = sector
        };
        var user = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Review",
            LastName = "Reviewer",
            Email = "reviewer@example.test",
            PasswordHash = "not-used"
        };
        var submission = new ComplianceSubmission
        {
            Id = Guid.NewGuid(),
            IndustryId = industry.Id,
            Industry = industry,
            SubmissionNumber = "REVIEW-FK-SUB",
            SubmissionTitle = "Reviewer FK test",
            SubmissionType = "Environmental",
            ReportingPeriodStart = new DateOnly(2025, 1, 1),
            ReportingPeriodEnd = new DateOnly(2025, 12, 31),
            FileUrl = "test",
            SubmittedAt = DateTime.UtcNow
        };
        var review = new ComplianceReview
        {
            Id = Guid.NewGuid(),
            ComplianceSubmissionId = submission.Id,
            ComplianceSubmission = submission,
            ReviewerUserId = user.Id,
            ReviewDate = DateTime.UtcNow,
            ReviewStatus = "Approved",
            Comments = "Reviewer FK test"
        };
        dbContext.AddRange(sector, industry, user, submission, review);

        await dbContext.SaveChangesAsync();

        Assert.Equal(
            user.Id,
            (await dbContext.ComplianceReviews.SingleAsync()).ReviewerUserId);
    }

    [Fact]
    public async Task SeedAsync_creates_repeatable_demo_data_and_three_role_types()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var dbContext = new ApplicationDbContext(options);

        var initialCredentials = await MockDataSeeder.SeedAsync(dbContext);
        var credentials = await MockDataSeeder.SeedAsync(dbContext);

        Assert.Equal(6, initialCredentials.Count);
        Assert.Equal(6, credentials.Count);
        Assert.Equal(
            6,
            credentials.Select(credential => credential.Email)
                .Distinct(StringComparer.Ordinal)
                .Count());
        Assert.Equal(
            6,
            credentials.Select(credential => credential.Password)
                .Distinct(StringComparer.Ordinal)
                .Count());
        var passwordPolicy = new PasswordPolicyService();
        foreach (var credential in credentials)
        {
            passwordPolicy.Validate(credential.Password);
            var user = await dbContext.Users.SingleAsync(
                seededUser => seededUser.Email == credential.Email);
            Assert.Equal(
                PasswordVerificationResult.Success,
                new PasswordHasher<User>().VerifyHashedPassword(
                    user,
                    user.PasswordHash,
                    credential.Password));
        }

        Assert.Equal(
            new[] { "Cement", "Paper", "Steel", "Sugar" },
            await dbContext.Sectors
                .OrderBy(sector => sector.Name)
                .Select(sector => sector.Name)
                .ToArrayAsync());
        Assert.Equal(1, await dbContext.Units.CountAsync());
        Assert.Equal(4, await dbContext.Locations.CountAsync());
        Assert.Equal(4, await dbContext.Industries.CountAsync());
        Assert.Equal(4, await dbContext.Plants.CountAsync());
        Assert.Equal(4, await dbContext.ContactPersons.CountAsync());
        Assert.Equal(4, await dbContext.IndustryDocuments.CountAsync());
        Assert.Equal(4, await dbContext.ESGProfiles.CountAsync());
        Assert.Equal(5, await dbContext.WasteCategories.CountAsync());
        Assert.Equal(8, await dbContext.WasteTypes.CountAsync());
        Assert.Equal(8, await dbContext.WasteInventories.CountAsync());
        Assert.Equal(8, await dbContext.MaterialPassports.CountAsync());
        Assert.Equal(8, await dbContext.WasteCertificates.CountAsync());
        Assert.Equal(8, await dbContext.MarketplaceListings.CountAsync());
        Assert.Equal(4, await dbContext.FavoriteListings.CountAsync());
        Assert.Equal(4, await dbContext.MarketplaceInquiries.CountAsync());
        Assert.Equal(8, await dbContext.MarketplaceViews.CountAsync());
        Assert.Equal(4, await dbContext.ExchangeMatches.CountAsync());
        Assert.Equal(2, await dbContext.ExchangeProposals.CountAsync());
        Assert.Equal(1, await dbContext.ExchangeAgreements.CountAsync());
        Assert.Equal(1, await dbContext.Transactions.CountAsync());
        Assert.Equal(2, await dbContext.Payments.CountAsync());
        Assert.Equal(1, await dbContext.Shipments.CountAsync());
        Assert.Equal(2, await dbContext.TransactionDocuments.CountAsync());
        Assert.Equal(4, await dbContext.ComplianceCertificates.CountAsync());
        Assert.Equal(4, await dbContext.ComplianceSubmissions.CountAsync());
        Assert.Equal(2, await dbContext.ComplianceReviews.CountAsync());
        Assert.Equal(1, await dbContext.CorrectiveActions.CountAsync());
        Assert.Equal(6, await dbContext.Users.CountAsync());
        Assert.Equal(3, await dbContext.Roles.CountAsync());
        Assert.Equal(6, await dbContext.UserRoles.CountAsync());
        Assert.Equal(5, await dbContext.Notifications.CountAsync());
        Assert.Equal(20, await dbContext.NotificationPreferences.CountAsync());
        Assert.Equal(1, await dbContext.ComplianceNotices.CountAsync());
        Assert.Equal(1, await dbContext.GeneratedReports.CountAsync());
        Assert.Equal(2, await dbContext.RegistrationApplications.CountAsync());
        Assert.Equal(
            5,
            await dbContext.RegistrationApplicationStatusHistory.CountAsync());
        Assert.Equal(
            1,
            await dbContext.RegistrationInformationRequests.CountAsync());
        Assert.Equal(
            3,
            await dbContext.RegistrationApplicationDocuments.CountAsync());
        Assert.Empty(await dbContext.RefreshTokens.ToListAsync());
        Assert.Empty(await dbContext.PasswordResetTokens.ToListAsync());
        Assert.Empty(await dbContext.AuditLogs.ToListAsync());
        Assert.All(
            await dbContext.Industries.ToListAsync(),
            industry => Assert.Equal("Active", industry.Status));
        Assert.All(
            await dbContext.Plants.ToListAsync(),
            plant => Assert.True(plant.IsVerified));
        Assert.All(
            await dbContext.MarketplaceListings.ToListAsync(),
            listing => Assert.True(listing.IsPublished));
        var superAdmin = await dbContext.Users.SingleAsync(
            user => user.Email == "demo.admin@circuforge.example.invalid");
        Assert.Single(
            await dbContext.UserRoles
                .Where(assignment =>
                    assignment.UserId == superAdmin.Id &&
                    !assignment.IsDeleted)
                .ToListAsync());
        Assert.Contains(
            await dbContext.UserRoles
                .Include(assignment => assignment.Role)
                .Where(assignment => assignment.UserId == superAdmin.Id)
                .Select(assignment => assignment.Role.Name)
                .ToListAsync(),
            roleName => roleName == AuthRoles.SuperAdmin);
        Assert.Single(await dbContext.UserRoles
            .Include(assignment => assignment.Role)
            .Where(assignment =>
                assignment.Role.Name == AuthRoles.GovernmentUser &&
                assignment.User.Email ==
                    "demo.government@circuforge.example.invalid")
            .ToListAsync());
        Assert.Equal(4, await dbContext.UserRoles
            .Include(assignment => assignment.Role)
            .CountAsync(assignment =>
                assignment.Role.Name == AuthRoles.IndustryAdmin));

        var transaction = await dbContext.Transactions.SingleAsync();
        var transactionInventory = await dbContext.WasteInventories
            .SingleAsync(inventory =>
                inventory.InventoryCode == "DEMO-STL-BLASTFURNACESLAG");
        var transactionListing = await dbContext.MarketplaceListings
            .SingleAsync(listing =>
                listing.ListingCode == "DEMO-STL-LST-BLASTFURNACESLAG");
        Assert.Equal(TransactionStatus.InTransit, transaction.Status);
        Assert.Equal(transaction.Quantity, transactionInventory.ReservedQuantity);
        Assert.Equal(
            transaction.InventoryReserved
                ? transactionInventory.Quantity - transaction.Quantity
                : transactionInventory.Quantity,
            transactionInventory.AvailableQuantity);
        Assert.Equal(transaction.Quantity, transactionListing.ReservedQuantity);
    }
}
