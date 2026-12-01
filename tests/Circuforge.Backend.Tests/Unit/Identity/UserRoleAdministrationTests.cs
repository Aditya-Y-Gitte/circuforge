using System.Security.Cryptography;
using System.Text;
using backend.Configuration;
using backend.Data;
using backend.DTOs.Users;
using backend.Models.Industries;
using backend.Models.Identity;
using backend.Modules.Identity;
using backend.Services.Auth;
using backend.Services.Infrastructure;
using backend.Services.Roles;
using backend.Services.Users;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Circuforge.Backend.Tests;

public sealed class UserRoleAdministrationTests
{
    [Fact]
    public async Task CreatingOrganizationUserReturnsOneTimeCodeWithoutAcceptingPassword()
    {
        var industryId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var role = new Role
        {
            Id = Guid.NewGuid(),
            Name = AuthRoles.IndustryAdmin,
            DisplayName = "Industry Admin",
            IsActive = true
        };
        await using var db = CreateDatabase();
        db.Industries.Add(new Industry
        {
            Id = industryId,
            CompanyName = "Example Organization"
        });
        db.Users.Add(new User
        {
            Id = adminId,
            IndustryId = industryId,
            Email = "admin@example.test",
            IsActive = true
        });
        db.Roles.Add(role);
        await db.SaveChangesAsync();

        var currentUser = new TestCurrentUser(
            adminId,
            industryId,
            AuthRoles.IndustryAdmin);
        var authService = CreateAuthService(db, currentUser);
        var userService = new UserService(
            db,
            currentUser,
            new PasswordHasher<User>(),
            authService,
            new TestClock());

        var result = await userService.CreateAsync(new CreateUserDto
        {
            IndustryId = industryId,
            FirstName = "New",
            LastName = "Member",
            Email = " NEW.MEMBER@example.test ",
            RoleId = role.Id
        });

        var createdUser = await db.Users.SingleAsync(user => user.Id == result.User.Id);
        var resetToken = await db.PasswordResetTokens.SingleAsync();
        Assert.Equal("new.member@example.test", createdUser.Email);
        Assert.False(createdUser.EmailVerified);
        Assert.NotEqual(result.ResetCode, createdUser.PasswordHash);
        Assert.Equal(
            Convert.ToHexString(SHA256.HashData(
                Encoding.UTF8.GetBytes(result.ResetCode))),
            resetToken.TokenHash);
        Assert.Equal(AuthRoles.IndustryAdmin, Assert.Single(result.User.Roles));
        Assert.Equal("CreateUser", (await db.AuditLogs
            .OrderBy(log => log.Action)
            .FirstAsync()).Action);
    }

    [Fact]
    public async Task IndustryAdminCannotCreateOrListUsersOutsideTheirOrganization()
    {
        var adminIndustryId = Guid.NewGuid();
        var otherIndustryId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var role = new Role
        {
            Id = Guid.NewGuid(),
            Name = AuthRoles.IndustryAdmin,
            DisplayName = "Industry Admin",
            IsActive = true
        };
        await using var db = CreateDatabase();
        db.Industries.AddRange(
            new Industry { Id = adminIndustryId, CompanyName = "Admin Organization" },
            new Industry { Id = otherIndustryId, CompanyName = "Other Organization" });
        db.Users.AddRange(
            new User
            {
                Id = adminId,
                IndustryId = adminIndustryId,
                Email = "admin@example.test",
                IsActive = true
            },
            new User
            {
                Id = otherUserId,
                IndustryId = otherIndustryId,
                Email = "other@example.test",
                IsActive = true
            });
        db.Roles.Add(role);
        await db.SaveChangesAsync();

        var currentUser = new TestCurrentUser(
            adminId,
            adminIndustryId,
            AuthRoles.IndustryAdmin);
        var userService = new UserService(
            db,
            currentUser,
            new PasswordHasher<User>(),
            CreateAuthService(db, currentUser),
            new TestClock());

        var page = await userService.GetAllAsync(
            new backend.DTOs.Common.PaginationRequestDto());
        Assert.DoesNotContain(page.Items, user => user.Id == otherUserId);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => userService.CreateAsync(new CreateUserDto
            {
                IndustryId = otherIndustryId,
                FirstName = "Out",
                LastName = "OfScope",
                Email = "out-of-scope@example.test",
                RoleId = role.Id
            }));
        Assert.DoesNotContain(
            await db.Users.ToListAsync(),
            user => user.Email == "out-of-scope@example.test");
    }

    [Fact]
    public async Task IndustryAdminCannotAssignGovernmentRole()
    {
        var industryId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var governmentRole = new Role
        {
            Id = Guid.NewGuid(),
            Name = AuthRoles.GovernmentUser,
            DisplayName = "Government User",
            IsActive = true
        };
        await using var db = CreateDatabase();
        db.Users.AddRange(
            new User
            {
                Id = adminId,
                IndustryId = industryId,
                Email = "admin@example.test",
                IsActive = true
            },
            new User
            {
                Id = targetId,
                IndustryId = industryId,
                Email = "target@example.test",
                IsActive = true
            });
        db.Roles.Add(governmentRole);
        await db.SaveChangesAsync();

        var currentUser = new TestCurrentUser(
            adminId,
            industryId,
            AuthRoles.IndustryAdmin);
        var userService = new UserService(
            db,
            currentUser,
            new PasswordHasher<User>(),
            CreateAuthService(db, currentUser),
            new TestClock());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => userService.AssignRoleAsync(targetId, governmentRole.Id));
        Assert.Empty(await db.UserRoles.ToListAsync());
    }

    [Fact]
    public async Task PlatformAdministratorCannotAssignUnsupportedCustomRole()
    {
        var administratorId = Guid.NewGuid();
        var targetId = Guid.NewGuid();
        var customRole = new Role
        {
            Id = Guid.NewGuid(),
            Name = "QUALITY_REVIEWER",
            DisplayName = "Quality Reviewer",
            IsActive = true
        };
        await using var db = CreateDatabase();
        db.Users.AddRange(
            new User
            {
                Id = administratorId,
                Email = "admin@example.test",
                IsActive = true
            },
            new User
            {
                Id = targetId,
                Email = "target@example.test",
                IsActive = true
            });
        db.Roles.Add(customRole);
        await db.SaveChangesAsync();

        var currentUser = new TestCurrentUser(
            administratorId,
            Guid.Empty,
            AuthRoles.SuperAdmin);
        var userService = new UserService(
            db,
            currentUser,
            new PasswordHasher<User>(),
            CreateAuthService(db, currentUser),
            new TestClock());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => userService.AssignRoleAsync(targetId, customRole.Id));
        Assert.Empty(await db.UserRoles.ToListAsync());
    }

    [Fact]
    public async Task PlatformAdministratorCanManageCustomRolesButNotBuiltInRoles()
    {
        var administratorId = Guid.NewGuid();
        var builtInRole = new Role
        {
            Id = Guid.NewGuid(),
            Name = AuthRoles.IndustryAdmin,
            DisplayName = "Industry Admin",
            IsActive = true
        };
        await using var db = CreateDatabase();
        db.Roles.Add(builtInRole);
        await db.SaveChangesAsync();

        var currentUser = new TestCurrentUser(
            administratorId,
            Guid.Empty,
            AuthRoles.SuperAdmin);
        var roleService = new RoleService(db, currentUser, new TestClock());

        var created = await roleService.CreateAsync(new backend.DTOs.Roles.CreateRoleDto
        {
            Name = "quality_reviewer",
            DisplayName = "Quality Reviewer"
        });
        Assert.Equal("QUALITY_REVIEWER", created.Name);

        var updated = await roleService.UpdateAsync(
            created.Id,
            new backend.DTOs.Roles.CreateRoleDto
            {
                Name = "quality_auditor",
                DisplayName = "Quality Auditor"
            });
        Assert.Equal("QUALITY_AUDITOR", updated.Name);
        await roleService.UpdateStatusAsync(
            created.Id,
            new backend.DTOs.Roles.UpdateRoleStatusDto { IsActive = false });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => roleService.UpdateAsync(
                builtInRole.Id,
                new backend.DTOs.Roles.CreateRoleDto
                {
                    Name = AuthRoles.IndustryAdmin,
                    DisplayName = "Changed Built-In"
                }));
    }

    private static ApplicationDbContext CreateDatabase() =>
        new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .ConfigureWarnings(warnings => warnings.Ignore(
                InMemoryEventId.TransactionIgnoredWarning))
            .Options);

    private static AuthService CreateAuthService(
        ApplicationDbContext db,
        ICurrentUserService currentUser) =>
        new(
            db,
            new TestJwtService(),
            new PasswordHasher<User>(),
            new TestPasswordPolicy(),
            currentUser,
            new TestClock(),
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

    private sealed class TestClock : IDateTimeProvider
    {
        public DateTime UtcNow =>
            new(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc);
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
