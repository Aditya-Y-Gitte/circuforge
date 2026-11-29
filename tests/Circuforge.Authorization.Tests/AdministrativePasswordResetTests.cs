using System.Security.Cryptography;
using System.Text;
using backend.Configuration;
using backend.Data;
using backend.Models.Identity;
using backend.Modules.Identity;
using backend.Services.Auth;
using backend.Services.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Circuforge.Authorization.Tests;

public sealed class AdministrativePasswordResetTests
{
    [Fact]
    public async Task OrganizationAdministratorReceivesOneTimeCodeForOwnIndustryUser()
    {
        var industryId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        await using var db = CreateDatabase();
        db.Users.AddRange(
            new User { Id = adminId, Email = "admin@example.test", IndustryId = industryId },
            new User { Id = targetId, Email = "user@example.test", IndustryId = industryId });
        await db.SaveChangesAsync();

        var service = CreateService(
            db,
            new TestCurrentUser(adminId, industryId, AuthRoles.OrganizationAdmin));
        var result = await service.IssueAdministrativePasswordResetAsync(targetId);
        var persistedToken = await db.PasswordResetTokens.SingleAsync();

        Assert.Equal(targetId, result.UserId);
        Assert.Matches("^[A-F0-9]{64}$", result.ResetCode);
        Assert.NotEqual(result.ResetCode, persistedToken.TokenHash);
        Assert.Equal(
            new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc).AddMinutes(30),
            result.ExpiresAt);
        Assert.Equal(
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(result.ResetCode))),
            persistedToken.TokenHash);
        Assert.Equal("IssueAdministrativePasswordReset",
            (await db.AuditLogs.SingleAsync()).Action);
    }

    [Fact]
    public async Task OrganizationAdministratorCannotIssueCodeAcrossIndustries()
    {
        var adminIndustryId = Guid.NewGuid();
        var targetIndustryId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        await using var db = CreateDatabase();
        db.Users.AddRange(
            new User { Id = adminId, Email = "admin@example.test", IndustryId = adminIndustryId },
            new User { Id = targetId, Email = "user@example.test", IndustryId = targetIndustryId });
        await db.SaveChangesAsync();

        var service = CreateService(
            db,
            new TestCurrentUser(adminId, adminIndustryId, AuthRoles.OrganizationAdmin));

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.IssueAdministrativePasswordResetAsync(targetId));
        Assert.Empty(await db.PasswordResetTokens.ToListAsync());
    }

    [Fact]
    public async Task IssuedCodeCanResetPasswordOnlyOnce()
    {
        var industryId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        await using var db = CreateDatabase();
        db.Users.AddRange(
            new User { Id = adminId, Email = "admin@example.test", IndustryId = industryId },
            new User { Id = targetId, Email = "user@example.test", IndustryId = industryId });
        await db.SaveChangesAsync();

        var hasher = new PasswordHasher<User>();
        var service = CreateService(
            db,
            new TestCurrentUser(adminId, industryId, AuthRoles.OrganizationAdmin),
            hasher);
        var issued = await service.IssueAdministrativePasswordResetAsync(targetId);
        var request = new backend.DTOs.Auth.ResetPasswordDto
        {
            Email = "user@example.test",
            Token = issued.ResetCode,
            NewPassword = "NewSecurePassword@123",
            ConfirmPassword = "NewSecurePassword@123"
        };

        var result = await service.ResetPasswordAsync(request);
        var target = await db.Users.SingleAsync(user => user.Id == targetId);

        Assert.True(result.Success);
        Assert.Equal(
            PasswordVerificationResult.Success,
            hasher.VerifyHashedPassword(
                target,
                target.PasswordHash,
                request.NewPassword));
        Assert.NotNull((await db.PasswordResetTokens.SingleAsync()).UsedAt);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => service.ResetPasswordAsync(request));
    }

    private static ApplicationDbContext CreateDatabase() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .ConfigureWarnings(warnings => warnings.Ignore(
                InMemoryEventId.TransactionIgnoredWarning))
            .Options);

    private static AuthService CreateService(
        ApplicationDbContext db,
        ICurrentUserService currentUser,
        IPasswordHasher<User>? passwordHasher = null) =>
        new(
            db,
            new TestJwtService(),
            passwordHasher ?? new PasswordHasher<User>(),
            new TestPasswordPolicy(),
            currentUser,
            new TestClock(new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc)),
            Options.Create(new JwtOptions
            {
                Issuer = "test",
                Audience = "test",
                SigningKey = "test-signing-key-with-at-least-thirty-two-characters"
            }),
            new HttpContextAccessor(),
            NullLogger<AuthService>.Instance);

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

    private sealed class TestClock(DateTime utcNow) : IDateTimeProvider
    {
        public DateTime UtcNow => utcNow;
    }

    private sealed class TestPasswordPolicy : IPasswordPolicyService
    {
        public void Validate(string password) { }
    }

    private sealed class TestJwtService : IJwtService
    {
        public string GenerateAccessToken(User user, string role, DateTime expiresAt) =>
            throw new NotSupportedException();

        public string GenerateRefreshToken() =>
            throw new NotSupportedException();

        public string HashToken(string token) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
