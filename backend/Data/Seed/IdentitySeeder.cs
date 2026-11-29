using backend.Models.Identity;
using backend.Modules.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace backend.Data.Seed;

/// <summary>
/// Seeds Phase 1 and preserved legacy Circuforge roles and initial platform users.
///
/// The operation is idempotent:
/// existing roles, users, and role assignments are reused.
/// </summary>
public static class IdentitySeeder
{
    /// <summary>
    /// Creates platform roles, a Government Super Administrator, and a Government Officer.
    /// </summary>
    public static async Task SeedAsync(
        IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            serviceProvider);

        using var scope =
            serviceProvider.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var passwordHasher = scope.ServiceProvider
            .GetRequiredService<
                IPasswordHasher<User>>();

        await SeedRolesAsync(
            dbContext,
            cancellationToken);

        await SeedUserAsync(
            dbContext,
            passwordHasher,
            new SeedUserRequest
            {
                FirstName = "Circuforge",
                LastName = "Administrator",
                Email = "admin@circuforge.com",
                Password = "Admin@123456",
                RoleName = AuthRoles.GovernmentSuperAdmin
            },
            cancellationToken);

        await SeedUserAsync(
            dbContext,
            passwordHasher,
            new SeedUserRequest
            {
                FirstName = "Government",
                LastName = "Officer",
                Email = "government@circuforge.com",
                Password = "Government@123456",
                RoleName = AuthRoles.GovernmentOfficer
            },
            cancellationToken);
    }

    private static async Task SeedRolesAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var definitions = new[]
        {
            new RoleDefinition(
                AuthRoles.GovernmentSuperAdmin,
                "Government Super Administrator",
                "Government platform administrator with full Phase 1 access."),

            new RoleDefinition(
                AuthRoles.GovernmentOfficer,
                "Government Officer",
                "Government officer with Phase 1 review and monitoring access."),

            new RoleDefinition(
                AuthRoles.OrganizationAdmin,
                "Organization Administrator",
                "Administrator for an approved participating organization."),

            new RoleDefinition(
                AuthRoles.OrganizationMember,
                "Organization Member",
                "Member with limited organization-level operational access."),

            new RoleDefinition(
                AuthRoles.SuperAdmin,
                "Legacy Super Administrator",
                "Legacy role retained for existing assignments; maps to Government Super Administrator access."),

            new RoleDefinition(
                AuthRoles.IndustryAdmin,
                "Legacy Industry Administrator",
                "Legacy role retained for existing assignments; maps to Organization Administrator access."),

            new RoleDefinition(
                AuthRoles.PlantUser,
                "Legacy Plant User",
                "Legacy role retained for existing assignments; maps to Organization Member access."),

            new RoleDefinition(
                AuthRoles.GovernmentUser,
                "Legacy Government User",
                "Legacy role retained for existing assignments; maps to Government Officer access."),

            new RoleDefinition(
                AuthRoles.ComplianceOfficer,
                "Legacy Compliance Officer",
                "Legacy role retained without an automatic Phase 1 privilege mapping."),

            new RoleDefinition(
                AuthRoles.Viewer,
                "Legacy Viewer",
                "Legacy role retained without an automatic Phase 1 privilege mapping.")
        };

        var utcNow = DateTime.UtcNow;

        foreach (var definition in definitions)
        {
            var role = await dbContext.Roles
                .FirstOrDefaultAsync(
                    existingRole =>
                        existingRole.Name ==
                        definition.Name,
                    cancellationToken);

            if (role is null)
            {
                role = new Role
                {
                    Id = Guid.NewGuid(),
                    Name = definition.Name,
                    DisplayName =
                        definition.DisplayName,
                    Description =
                        definition.Description,
                    IsActive = true,
                    CreatedAt = utcNow,
                    IsDeleted = false
                };

                await dbContext.Roles.AddAsync(
                    role,
                    cancellationToken);
            }
        }

        await dbContext.SaveChangesAsync(
            cancellationToken);
    }

    private static async Task SeedUserAsync(
        ApplicationDbContext dbContext,
        IPasswordHasher<User> passwordHasher,
        SeedUserRequest request,
        CancellationToken cancellationToken)
    {
        var email = request.Email
            .Trim()
            .ToLowerInvariant();

        var role = await dbContext.Roles
            .FirstOrDefaultAsync(
                existingRole =>
                    existingRole.Name ==
                        request.RoleName &&
                    existingRole.IsActive &&
                    !existingRole.IsDeleted,
                cancellationToken)
            ?? throw new InvalidOperationException(
                $"Required role '{request.RoleName}' " +
                "was not found.");

        var user = await dbContext.Users
            .FirstOrDefaultAsync(
                existingUser =>
                    existingUser.Email.ToLower() ==
                    email,
                cancellationToken);

        var utcNow = DateTime.UtcNow;

        if (user is null)
        {
            user = new User
            {
                Id = Guid.NewGuid(),
                IndustryId = null,
                FirstName = request.FirstName,
                LastName = request.LastName,
                Email = email,
                IsActive = true,
                EmailVerified = true,
                FailedLoginAttempts = 0,
                LockoutEnd = null,
                LastFailedLoginAt = null,
                CreatedAt = utcNow,
                IsDeleted = false
            };

            user.PasswordHash =
                passwordHasher.HashPassword(
                    user,
                    request.Password);

            await dbContext.Users.AddAsync(
                user,
                cancellationToken);

            await dbContext.SaveChangesAsync(
                cancellationToken);
        }
        else
        {
            user.IsActive = true;
            user.EmailVerified = true;
            user.IsDeleted = false;
            user.UpdatedAt = utcNow;

            // Existing passwords are intentionally not overwritten.
            await dbContext.SaveChangesAsync(
                cancellationToken);
        }

        var existingAssignment =
            await dbContext.UserRoles
                .FirstOrDefaultAsync(
                    userRole =>
                        userRole.UserId == user.Id &&
                        userRole.RoleId == role.Id,
                    cancellationToken);

        if (existingAssignment is null)
        {
            await dbContext.UserRoles.AddAsync(
                new UserRole
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    RoleId = role.Id,
                    AssignedAt = utcNow,
                    AssignedByUserId = null,
                    CreatedAt = utcNow,
                    IsDeleted = false
                },
                cancellationToken);
        }
        else if (existingAssignment.IsDeleted)
        {
            existingAssignment.IsDeleted = false;
            existingAssignment.AssignedAt = utcNow;
            existingAssignment.UpdatedAt = utcNow;
        }

        await dbContext.SaveChangesAsync(
            cancellationToken);
    }

    private sealed record RoleDefinition(
        string Name,
        string DisplayName,
        string Description);

    private sealed class SeedUserRequest
    {
        public string FirstName { get; init; }
            = string.Empty;

        public string LastName { get; init; }
            = string.Empty;

        public string Email { get; init; }
            = string.Empty;

        public string Password { get; init; }
            = string.Empty;

        public string RoleName { get; init; }
            = string.Empty;
    }
}
