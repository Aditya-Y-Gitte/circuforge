using backend.Models.Identity;
using backend.Modules.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace backend.Data.Seed;

/// <summary>
/// Seeds the supported Circuforge roles and initial administrative users.
///
/// The operation is idempotent:
/// existing roles, users, and role assignments are reused.
/// </summary>
public static class IdentitySeeder
{
    /// <summary>
    /// Creates the supported roles, a Super Admin, and a Government User.
    /// </summary>
    public static async Task<IReadOnlyList<SeededAccountCredential>> SeedAsync(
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

        var credentials = new List<SeededAccountCredential>();
        var superAdminCredential = await SeedUserAsync(
            dbContext,
            passwordHasher,
            new SeedUserRequest
            {
                FirstName = "Circuforge",
                LastName = "Administrator",
                Email = "admin@circuforge.com",
                RoleName = AuthRoles.SuperAdmin
            },
            cancellationToken);
        if (superAdminCredential is not null)
        {
            credentials.Add(superAdminCredential);
        }

        var governmentCredential = await SeedUserAsync(
            dbContext,
            passwordHasher,
            new SeedUserRequest
            {
                FirstName = "Government",
                LastName = "User",
                Email = "government@circuforge.com",
                RoleName = AuthRoles.GovernmentUser
            },
            cancellationToken);
        if (governmentCredential is not null)
        {
            credentials.Add(governmentCredential);
        }

        return credentials;
    }

    private static async Task SeedRolesAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var definitions = new[]
        {
            new RoleDefinition(
                AuthRoles.SuperAdmin,
                "Super Admin",
                "Platform administrator with full access."),

            new RoleDefinition(
                AuthRoles.GovernmentUser,
                "Government User",
                "Government access for review and monitoring workflows."),

            new RoleDefinition(
                AuthRoles.IndustryAdmin,
                "Industry Admin",
                "Administrator and user access for a participating industry.")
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

    private static async Task<SeededAccountCredential?> SeedUserAsync(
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
        SeededAccountCredential? credential = null;

        if (user is null)
        {
            var password = DemoPasswordGenerator.Generate();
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
                    password);
            credential = new SeededAccountCredential(
                email,
                password);

            await dbContext.Users.AddAsync(
                user,
                cancellationToken);
        }
        else
        {
            user.IsActive = true;
            user.EmailVerified = true;
            user.IsDeleted = false;
            user.UpdatedAt = utcNow;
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
        return credential;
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

        public string RoleName { get; init; }
            = string.Empty;
    }
}
