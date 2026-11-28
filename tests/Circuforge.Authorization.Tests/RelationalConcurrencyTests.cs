using backend.Data;
using backend.Models.Identity;
using backend.Models.Masters;
using backend.Models.Registration;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Circuforge.Authorization.Tests;

public sealed class RelationalConcurrencyTests
{
    [Fact]
    public async Task RefreshTokenRotationAllowsOnlyOneStaleWriter()
    {
        await using var database = await RelationalTestDatabase.CreateAsync();
        var tokenId = await database.SeedRefreshTokenAsync();

        await using var winner = database.CreateContext();
        await using var loser = database.CreateContext();
        var winnerToken = await winner.RefreshTokens.SingleAsync(item => item.Id == tokenId);
        var loserToken = await loser.RefreshTokens.SingleAsync(item => item.Id == tokenId);
        var now = DateTime.UtcNow;

        winnerToken.RevokedAt = now;
        winnerToken.RevocationReason = "Rotation";
        loserToken.RevokedAt = now.AddMilliseconds(1);
        loserToken.RevocationReason = "Rotation";

        await winner.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => loser.SaveChangesAsync());
    }

    [Fact]
    public async Task ReviewDecisionAllowsOnlyOneStaleWriter()
    {
        await using var database = await RelationalTestDatabase.CreateAsync();
        var applicationId = await database.SeedRegistrationApplicationAsync();

        await using var winner = database.CreateContext();
        await using var loser = database.CreateContext();
        var approved = await winner.RegistrationApplications
            .SingleAsync(item => item.Id == applicationId);
        var rejected = await loser.RegistrationApplications
            .SingleAsync(item => item.Id == applicationId);

        approved.Status = RegistrationApplicationStatuses.Approved;
        rejected.Status = RegistrationApplicationStatuses.Rejected;

        await winner.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(
            () => loser.SaveChangesAsync());
    }

    private sealed class RelationalTestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly DbContextOptions<ApplicationDbContext> _options;

        private RelationalTestDatabase(
            SqliteConnection connection,
            DbContextOptions<ApplicationDbContext> options)
        {
            _connection = connection;
            _options = options;
        }

        public static async Task<RelationalTestDatabase> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(connection)
                .Options;
            var database = new RelationalTestDatabase(connection, options);
            await using var context = database.CreateContext();
            await context.Database.EnsureCreatedAsync();
            return database;
        }

        public ApplicationDbContext CreateContext() => new(_options);

        public async Task<Guid> SeedRefreshTokenAsync()
        {
            await using var context = CreateContext();
            var user = new User
            {
                Id = Guid.NewGuid(),
                FirstName = "Concurrency",
                LastName = "Tester",
                Email = $"concurrency-{Guid.NewGuid():N}@example.test",
                PasswordHash = "not-used",
                IsActive = true
            };
            var token = new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                User = user,
                TokenHash = Convert.ToHexString(Guid.NewGuid().ToByteArray()),
                Role = "GOVERNMENT_OFFICER",
                ExpiresAt = DateTime.UtcNow.AddHours(1)
            };
            context.AddRange(user, token);
            await context.SaveChangesAsync();
            return token.Id;
        }

        public async Task<Guid> SeedRegistrationApplicationAsync()
        {
            await using var context = CreateContext();
            var sector = new Sector
            {
                Id = Guid.NewGuid(),
                Name = $"Concurrency-{Guid.NewGuid():N}"
            };
            var application = new RegistrationApplication
            {
                Id = Guid.NewGuid(),
                ApplicationReference = $"APP-{Guid.NewGuid():N}",
                TrackingSecretHash = Convert.ToHexString(Guid.NewGuid().ToByteArray()),
                Status = RegistrationApplicationStatuses.UnderReview,
                CompanyName = "Concurrency Test Organization",
                GSTIN = $"GST-{Guid.NewGuid():N}",
                CIN = $"CIN-{Guid.NewGuid():N}",
                Email = $"organization-{Guid.NewGuid():N}@example.test",
                Phone = "1000000000",
                RegisteredAddress = "Test address",
                SectorId = sector.Id,
                Sector = sector,
                PrimaryPlantName = "Test Plant",
                PrimaryPlantCode = $"PLT-{Guid.NewGuid():N}",
                PrimaryPlantType = "Manufacturing",
                PrimaryPlantAddress = "Plant address",
                PrimaryContactName = "Test Contact",
                PrimaryContactDesignation = "Manager",
                PrimaryContactEmail = $"contact-{Guid.NewGuid():N}@example.test",
                PrimaryContactPhone = "1000000001"
            };
            context.AddRange(sector, application);
            await context.SaveChangesAsync();
            return application.Id;
        }

        public async ValueTask DisposeAsync() => await _connection.DisposeAsync();
    }
}
