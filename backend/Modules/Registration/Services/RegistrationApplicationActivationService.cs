using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using backend.Data;
using backend.DTOs.Common;
using backend.Modules.Registration.Contracts;
using backend.Models.Audit;
using backend.Models.Identity;
using backend.Models.Registration;
using backend.Modules.Identity;
using backend.Services.Auth;
using backend.Services.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace backend.Modules.Registration.Services;

/// <summary>
/// Activates the first administrator account after application approval.
/// Possession of the application's tracking secret is required; no default
/// password or externally delivered credential is created.
/// </summary>
public sealed class RegistrationApplicationActivationService
    : IRegistrationApplicationActivationService
{
    private const string ActivationAuditAction = "ActivateOrganizationAdministrator";
    private readonly ApplicationDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IPasswordPolicyService _passwordPolicy;
    private readonly IDateTimeProvider _clock;

    public RegistrationApplicationActivationService(
        ApplicationDbContext db,
        IPasswordHasher<User> passwordHasher,
        IPasswordPolicyService passwordPolicy,
        IDateTimeProvider clock)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _passwordHasher = passwordHasher ?? throw new ArgumentNullException(nameof(passwordHasher));
        _passwordPolicy = passwordPolicy ?? throw new ArgumentNullException(nameof(passwordPolicy));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task<OperationResultDto> ActivateAsync(
        ActivateRegistrationApplicationDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequireText(request.ApplicationReference, nameof(request.ApplicationReference));
        RequireText(request.TrackingSecret, nameof(request.TrackingSecret));
        _passwordPolicy.Validate(request.Password);

        if (!string.Equals(request.Password, request.ConfirmPassword, StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Password and confirmation do not match.",
                nameof(request.ConfirmPassword));
        }

        var applicationReference = request.ApplicationReference.Trim();
        var application = await _db.RegistrationApplications
            .SingleOrDefaultAsync(item =>
                !item.IsDeleted && item.ApplicationReference == applicationReference,
                cancellationToken);
        var suppliedHash = HashTrackingSecret(request.TrackingSecret);
        var expectedHash = application?.TrackingSecretHash ?? new string('0', 64);

        if (application is null ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expectedHash),
                Encoding.UTF8.GetBytes(suppliedHash)))
        {
            throw new KeyNotFoundException("The application could not be found.");
        }

        if (application.Status != RegistrationApplicationStatuses.Approved ||
            !application.ApprovedIndustryId.HasValue)
        {
            throw new InvalidOperationException(
                "Only approved registration applications can be activated.");
        }

        var industryId = application.ApprovedIndustryId.Value;
        var industryExists = await _db.Industries.AnyAsync(industry =>
            industry.Id == industryId && !industry.IsDeleted,
            cancellationToken);
        if (!industryExists)
        {
            throw new InvalidOperationException(
                "The approved registration application has no provisioned industry.");
        }

        var role = await _db.Roles.SingleOrDefaultAsync(existingRole =>
            existingRole.Name == AuthRoles.OrganizationAdmin &&
            existingRole.IsActive &&
            !existingRole.IsDeleted,
            cancellationToken)
            ?? throw new InvalidOperationException(
                $"The required role '{AuthRoles.OrganizationAdmin}' is not available.");

        var email = application.PrimaryContactEmail.Trim().ToLowerInvariant();
        var existingUser = await _db.Users.SingleOrDefaultAsync(user =>
            user.Email.ToLower() == email,
            cancellationToken);

        if (existingUser is not null &&
            (existingUser.IsDeleted ||
             existingUser.IndustryId != industryId ||
             !existingUser.IsActive))
        {
            throw new InvalidOperationException(
                "The primary contact email is already associated with another account.");
        }

        if (existingUser is not null &&
            _passwordHasher.VerifyHashedPassword(
                existingUser,
                existingUser.PasswordHash,
                request.Password) == PasswordVerificationResult.Failed)
        {
            throw new InvalidOperationException(
                "The applicant account is already activated. Use password recovery if needed.");
        }

        var now = _clock.UtcNow;
        var createdUser = existingUser is null;
        var user = existingUser ?? CreateUser(application, industryId, email, now);

        if (createdUser)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
            _db.Users.Add(user);
        }

        var roleAssignment = await _db.UserRoles.SingleOrDefaultAsync(assignment =>
            assignment.UserId == user.Id && assignment.RoleId == role.Id,
            cancellationToken);
        var createdRoleAssignment = roleAssignment is null;
        var reactivatedRoleAssignment = false;

        if (roleAssignment is null)
        {
            roleAssignment = new UserRole
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                RoleId = role.Id,
                AssignedAt = now,
                CreatedAt = now,
                IsDeleted = false
            };
            _db.UserRoles.Add(roleAssignment);
        }
        else if (roleAssignment.IsDeleted)
        {
            throw new InvalidOperationException(
                "The applicant account is already activated. " +
                "A removed organization administrator role cannot be restored through activation.");
        }

        if (createdUser || createdRoleAssignment || reactivatedRoleAssignment)
        {
            _db.AuditLogs.Add(new AuditLog
            {
                Id = Guid.NewGuid(),
                Module = "Registration",
                Action = ActivationAuditAction,
                EntityName = nameof(RegistrationApplication),
                EntityId = application.Id,
                Description = "Approved applicant activated the organization administrator account.",
                NewValuesJson = JsonSerializer.Serialize(new
                {
                    UserId = user.Id,
                    IndustryId = industryId,
                    RoleId = role.Id,
                    CreatedUser = createdUser,
                    CreatedRoleAssignment = createdRoleAssignment,
                    ReactivatedRoleAssignment = reactivatedRoleAssignment
                }),
                EventTimestamp = now,
                CreatedAt = now
            });
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        return new OperationResultDto
        {
            Success = true,
            Message = "Organization administrator activated successfully. You can now sign in."
        };
    }

    private static User CreateUser(
        RegistrationApplication application,
        Guid industryId,
        string email,
        DateTime now)
    {
        var nameParts = application.PrimaryContactName
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var firstName = nameParts.FirstOrDefault() ?? "Administrator";
        var lastName = nameParts.Length > 1
            ? string.Join(' ', nameParts.Skip(1))
            : string.Empty;

        return new User
        {
            Id = Guid.NewGuid(),
            IndustryId = industryId,
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            Phone = application.PrimaryContactPhone,
            IsActive = true,
            EmailVerified = false,
            CreatedAt = now,
            IsDeleted = false
        };
    }

    private static string HashTrackingSecret(string trackingSecret) =>
        Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(trackingSecret)));

    private static void RequireText(string? value, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{propertyName} is required.", propertyName);
        }
    }
}
