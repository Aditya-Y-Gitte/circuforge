using backend.Models.Identity;
using backend.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace backend.Data.Seed;

/// <summary>
/// Seeds canonical Circuforge roles and initial platform users.
///
/// The operation is idempotent:
/// existing roles, users, and role assignments are reused.
/// </summary>
public static class IdentitySeeder
{
    /// <summary>
    /// Creates platform roles, a Super Admin, and a Government user.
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
                RoleName = AuthRoles.SuperAdmin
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
                RoleName = AuthRoles.GovernmentUser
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
                AuthRoles.SuperAdmin,
                "Super Administrator",
                "Platform administrator with full access."),

            new RoleDefinition(
                AuthRoles.IndustryAdmin,
                "Industry Administrator",
                "Administrator for an approved industry."),

            new RoleDefinition(
                AuthRoles.PlantUser,
                "Plant User",
                "Operational user associated with an industry."),

            new RoleDefinition(
                AuthRoles.GovernmentUser,
                "Government User",
                "Government officer with regulatory access."),

            new RoleDefinition(
                AuthRoles.ComplianceOfficer,
                "Compliance Officer",
                "Compliance-management user."),

            new RoleDefinition(
                AuthRoles.Viewer,
                "Viewer",
                "Read-only platform user.")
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
            else
            {
                role.DisplayName =
                    definition.DisplayName;

                role.Description =
                    definition.Description;

                role.IsActive = true;
                role.IsDeleted = false;
                role.UpdatedAt = utcNow;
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