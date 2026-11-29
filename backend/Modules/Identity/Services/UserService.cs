using System.Security.Cryptography;
using backend.Data;
using backend.DTOs.Common;
using backend.DTOs.Roles;
using backend.DTOs.Users;
using backend.Models.Audit;
using backend.Models.Identity;
using backend.Modules.Identity;
using backend.Services.Auth;
using backend.Services.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Users;

public sealed class UserService : IUserService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IAuthService _authService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public UserService(
        ApplicationDbContext db,
        ICurrentUserService currentUser,
        IPasswordHasher<User> passwordHasher,
        IAuthService authService,
        IDateTimeProvider dateTimeProvider)
    {
        _db = db;
        _currentUser = currentUser;
        _passwordHasher = passwordHasher;
        _authService = authService;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<PaginationResponseDto<UserDetailsDto>> GetAllAsync(
        PaginationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidatePagination(request);

        var users = ApplyScope(_db.Users.AsNoTracking())
            .Where(user => !user.IsDeleted);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var search = request.SearchTerm.Trim().ToLowerInvariant();
            users = users.Where(user =>
                user.Email.ToLower().Contains(search) ||
                user.FirstName.ToLower().Contains(search) ||
                user.LastName.ToLower().Contains(search));
        }

        var totalRecords = await users.LongCountAsync(cancellationToken);
        var sortedUsers = request.SortBy?.Trim().ToLowerInvariant() switch
        {
            "firstname" => request.SortDescending
                ? users.OrderByDescending(user => user.FirstName).ThenBy(user => user.Id)
                : users.OrderBy(user => user.FirstName).ThenBy(user => user.Id),
            "email" => request.SortDescending
                ? users.OrderByDescending(user => user.Email).ThenBy(user => user.Id)
                : users.OrderBy(user => user.Email).ThenBy(user => user.Id),
            "lastloginat" => request.SortDescending
                ? users.OrderByDescending(user => user.LastLoginAt).ThenBy(user => user.Id)
                : users.OrderBy(user => user.LastLoginAt).ThenBy(user => user.Id),
            _ => request.SortDescending
                ? users.OrderByDescending(user => user.CreatedAt).ThenBy(user => user.Id)
                : users.OrderBy(user => user.CreatedAt).ThenBy(user => user.Id)
        };

        var pageUsers = await sortedUsers
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Include(user => user.Industry)
            .Include(user => user.UserRoles.Where(userRole => !userRole.IsDeleted))
                .ThenInclude(userRole => userRole.Role)
            .ToListAsync(cancellationToken);

        return new PaginationResponseDto<UserDetailsDto>
        {
            Items = pageUsers.Select(MapUser).ToList(),
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalRecords = totalRecords,
            TotalPages = (int)Math.Min(
                int.MaxValue,
                Math.Ceiling(totalRecords / (double)request.PageSize))
        };
    }

    public async Task<UserDetailsDto> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await GetScopedUserAsync(userId, cancellationToken);
        return MapUser(user);
    }

    public async Task<CreatedUserDto> CreateAsync(
        CreateUserDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequireAdministrator();

        var firstName = RequireText(request.FirstName, nameof(request.FirstName), 100);
        var lastName = RequireText(request.LastName, nameof(request.LastName), 100);
        var email = RequireText(request.Email, nameof(request.Email), 320)
            .ToLowerInvariant();
        if (!System.Net.Mail.MailAddress.TryCreate(email, out var address) ||
            !string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("A valid email address is required.", nameof(request));
        }

        if (request.Phone?.Length > 30)
        {
            throw new ArgumentException("Phone number cannot exceed 30 characters.", nameof(request));
        }

        var isPlatformAdministrator = IsPlatformAdministrator();
        var industryId = request.IndustryId;
        if (!isPlatformAdministrator)
        {
            if (!_currentUser.IndustryId.HasValue ||
                industryId != _currentUser.IndustryId)
            {
                throw new UnauthorizedAccessException(
                    "Organization administrators can only create users in their organization.");
            }
        }

        if (industryId.HasValue &&
            !await _db.Industries.AnyAsync(
                industry => industry.Id == industryId &&
                            !industry.IsDeleted,
                cancellationToken))
        {
            throw new KeyNotFoundException("Organization was not found.");
        }

        if (await _db.Users.AnyAsync(
                user => user.Email.ToLower() == email,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "A user with this email address already exists.");
        }

        var role = await GetAssignableRoleAsync(
            request.RoleId,
            cancellationToken);
        if (RequiresOrganization(role.Name) && !industryId.HasValue)
        {
            throw new ArgumentException(
                "Organization roles require an organization assignment.",
                nameof(request));
        }

        var now = _dateTimeProvider.UtcNow;
        var user = new User
        {
            Id = Guid.NewGuid(),
            IndustryId = industryId,
            CreatedByUserId = _currentUser.UserId,
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            Phone = string.IsNullOrWhiteSpace(request.Phone)
                ? null
                : request.Phone.Trim(),
            IsActive = true,
            EmailVerified = false,
            FailedLoginAttempts = 0,
            CreatedAt = now,
            IsDeleted = false
        };
        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            Convert.ToHexString(RandomNumberGenerator.GetBytes(48)));

        user.UserRoles.Add(new UserRole
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            RoleId = role.Id,
            AssignedAt = now,
            AssignedByUserId = _currentUser.UserId,
            CreatedAt = now,
            IsDeleted = false
        });

        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);
        await _db.Users.AddAsync(user, cancellationToken);
        AddAudit(
            "CreateUser",
            user.Id,
            $"Created user account {user.Id} with role {role.Name}.");
        await _db.SaveChangesAsync(cancellationToken);

        var reset = await _authService.IssueAdministrativePasswordResetAsync(
            user.Id,
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var savedUser = await _db.Users
            .AsNoTracking()
            .Where(candidate => candidate.Id == user.Id)
            .Include(candidate => candidate.Industry)
            .Include(candidate => candidate.UserRoles.Where(userRole => !userRole.IsDeleted))
                .ThenInclude(userRole => userRole.Role)
            .SingleAsync(cancellationToken);

        return new CreatedUserDto
        {
            User = MapUser(savedUser),
            ResetCode = reset.ResetCode,
            ResetCodeExpiresAt = reset.ExpiresAt
        };
    }

    public async Task<UserDetailsDto> UpdateAsync(
        Guid userId,
        UpdateUserDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = await GetScopedUserAsync(userId, cancellationToken);

        user.FirstName = RequireText(request.FirstName, nameof(request.FirstName), 100);
        user.LastName = RequireText(request.LastName, nameof(request.LastName), 100);
        if (request.Phone?.Length > 30)
        {
            throw new ArgumentException("Phone number cannot exceed 30 characters.", nameof(request));
        }

        if (request.ProfileImageUrl?.Length > 2048)
        {
            throw new ArgumentException(
                "Profile image URL cannot exceed 2048 characters.",
                nameof(request));
        }

        var isPlatformAdministrator = IsPlatformAdministrator();
        if (!isPlatformAdministrator &&
            request.IndustryId.HasValue &&
            request.IndustryId != user.IndustryId)
        {
            throw new UnauthorizedAccessException(
                "Organization administrators cannot move users between organizations.");
        }

        if (isPlatformAdministrator &&
            request.IndustryId.HasValue &&
            request.IndustryId != user.IndustryId &&
            !await _db.Industries.AnyAsync(
                industry => industry.Id == request.IndustryId &&
                            !industry.IsDeleted,
                cancellationToken))
        {
            throw new KeyNotFoundException("Organization was not found.");
        }

        if (!request.IndustryId.HasValue &&
            user.UserRoles.Any(userRole =>
                !userRole.IsDeleted &&
                userRole.Role.IsActive &&
                !userRole.Role.IsDeleted &&
                RequiresOrganization(userRole.Role.Name)))
        {
            throw new InvalidOperationException(
                "Users with organization roles must remain assigned to an organization.");
        }

        if (isPlatformAdministrator)
        {
            user.IndustryId = request.IndustryId;
        }
        user.Phone = string.IsNullOrWhiteSpace(request.Phone)
            ? null
            : request.Phone.Trim();
        user.ProfileImageUrl = string.IsNullOrWhiteSpace(request.ProfileImageUrl)
            ? null
            : request.ProfileImageUrl.Trim();
        user.UpdatedAt = _dateTimeProvider.UtcNow;
        user.UpdatedByUserId = _currentUser.UserId;
        AddAudit("UpdateUser", user.Id, $"Updated user profile {user.Id}.");

        await _db.SaveChangesAsync(cancellationToken);
        return MapUser(user);
    }

    public async Task UpdateStatusAsync(
        Guid userId,
        UpdateUserStatusDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = await GetScopedUserAsync(userId, cancellationToken);
        if (user.Id == _currentUser.UserId && !request.IsActive)
        {
            throw new InvalidOperationException(
                "Administrators cannot deactivate their own account.");
        }

        if (user.IsActive == request.IsActive)
        {
            return;
        }

        if (request.IsActive &&
            !user.UserRoles.Any(userRole =>
                !userRole.IsDeleted &&
                userRole.Role.IsActive &&
                !userRole.Role.IsDeleted))
        {
            throw new InvalidOperationException(
                "A user must have an active role before the account can be activated.");
        }

        if (!request.IsActive)
        {
            foreach (var administratorRole in user.UserRoles
                         .Where(userRole =>
                             !userRole.IsDeleted &&
                             userRole.Role.IsActive &&
                             !userRole.Role.IsDeleted &&
                             IsAdministratorRole(userRole.Role.Name)))
            {
                if (!await HasAnotherActiveAdministratorAsync(
                        user,
                        administratorRole.Role.Name,
                        cancellationToken))
                {
                    throw new InvalidOperationException(
                        "The last active administrator cannot be deactivated.");
                }
            }
        }

        var now = _dateTimeProvider.UtcNow;
        user.IsActive = request.IsActive;
        user.UpdatedAt = now;
        user.UpdatedByUserId = _currentUser.UserId;
        if (!request.IsActive)
        {
            var refreshTokens = await _db.RefreshTokens
                .Where(token =>
                    token.UserId == user.Id &&
                    !token.IsDeleted &&
                    !token.RevokedAt.HasValue)
                .ToListAsync(cancellationToken);
            foreach (var token in refreshTokens)
            {
                token.RevokedAt = now;
                token.RevocationReason = "AdministrativelyDeactivated";
                token.UpdatedAt = now;
            }

            var resetTokens = await _db.PasswordResetTokens
                .Where(token =>
                    token.UserId == user.Id &&
                    !token.IsDeleted &&
                    !token.UsedAt.HasValue &&
                    !token.RevokedAt.HasValue)
                .ToListAsync(cancellationToken);
            foreach (var token in resetTokens)
            {
                token.RevokedAt = now;
                token.RevocationReason = "AdministrativelyDeactivated";
                token.UpdatedAt = now;
            }
        }

        AddAudit(
            request.IsActive ? "ActivateUser" : "DeactivateUser",
            user.Id,
            $"Changed user {user.Id} active status to {request.IsActive}.");
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task AssignRoleAsync(
        Guid userId,
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        var user = await GetScopedUserAsync(userId, cancellationToken);
        var role = await GetAssignableRoleAsync(roleId, cancellationToken);
        if (RequiresOrganization(role.Name) && !user.IndustryId.HasValue)
        {
            throw new InvalidOperationException(
                "Organization roles can only be assigned to users in an organization.");
        }

        var assignment = await _db.UserRoles
            .FirstOrDefaultAsync(
                item => item.UserId == user.Id && item.RoleId == role.Id,
                cancellationToken);
        if (assignment is not null && !assignment.IsDeleted)
        {
            return;
        }

        var now = _dateTimeProvider.UtcNow;
        if (assignment is null)
        {
            assignment = new UserRole
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                RoleId = role.Id,
                CreatedAt = now
            };
            await _db.UserRoles.AddAsync(assignment, cancellationToken);
        }

        assignment.IsDeleted = false;
        assignment.AssignedAt = now;
        assignment.AssignedByUserId = _currentUser.UserId;
        assignment.UpdatedAt = now;
        AddAudit(
            "AssignUserRole",
            user.Id,
            $"Assigned role {role.Name} to user {user.Id}.");
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveRoleAsync(
        Guid userId,
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        if (roleId == Guid.Empty)
        {
            throw new ArgumentException("Role identifier is required.", nameof(roleId));
        }

        var user = await GetScopedUserAsync(userId, cancellationToken);
        if (user.Id == _currentUser.UserId)
        {
            throw new InvalidOperationException(
                "Administrators cannot change their own roles.");
        }

        var assignment = await _db.UserRoles
            .Include(item => item.Role)
            .FirstOrDefaultAsync(
                item => item.UserId == user.Id &&
                        item.RoleId == roleId &&
                        !item.IsDeleted,
                cancellationToken);
        if (assignment is null)
        {
            return;
        }

        if (assignment.Role.IsActive &&
            !assignment.Role.IsDeleted &&
            IsAdministratorRole(assignment.Role.Name) &&
            !await HasAnotherActiveAdministratorAsync(
                user,
                assignment.Role.Name,
                cancellationToken,
                assignment.Id))
        {
            throw new InvalidOperationException(
                "The last active administrator role cannot be removed.");
        }

        var activeAssignments = await _db.UserRoles
            .CountAsync(
                item => item.UserId == user.Id &&
                        !item.IsDeleted &&
                        item.Role.IsActive &&
                        !item.Role.IsDeleted,
                cancellationToken);
        if (assignment.Role.IsActive &&
            !assignment.Role.IsDeleted &&
            activeAssignments <= 1)
        {
            throw new InvalidOperationException(
                "A user must retain at least one active role.");
        }

        assignment.IsDeleted = true;
        assignment.UpdatedAt = _dateTimeProvider.UtcNow;
        AddAudit(
            "RemoveUserRole",
            user.Id,
            $"Removed role {assignment.Role.Name} from user {user.Id}.");
        await _db.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<User> ApplyScope(IQueryable<User> users)
    {
        if (IsPlatformAdministrator())
        {
            return users;
        }

        RequireOrganizationAdministrator();
        if (!_currentUser.IndustryId.HasValue)
        {
            throw new UnauthorizedAccessException(
                "Organization administrators must have an organization scope.");
        }

        var industryId = _currentUser.IndustryId.Value;
        return users.Where(user => user.IndustryId == industryId);
    }

    private async Task<User> GetScopedUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User identifier is required.", nameof(userId));
        }

        var user = await ApplyScope(_db.Users)
            .Where(candidate => candidate.Id == userId && !candidate.IsDeleted)
            .Include(candidate => candidate.Industry)
            .Include(candidate => candidate.UserRoles.Where(userRole => !userRole.IsDeleted))
                .ThenInclude(userRole => userRole.Role)
            .FirstOrDefaultAsync(cancellationToken);
        return user ?? throw new KeyNotFoundException("User was not found.");
    }

    private async Task<Role> GetAssignableRoleAsync(
        Guid roleId,
        CancellationToken cancellationToken)
    {
        if (roleId == Guid.Empty)
        {
            throw new ArgumentException("Role identifier is required.", nameof(roleId));
        }

        var role = await _db.Roles.FirstOrDefaultAsync(
                candidate =>
                    candidate.Id == roleId &&
                    candidate.IsActive &&
                    !candidate.IsDeleted,
                cancellationToken)
            ?? throw new KeyNotFoundException("Role was not found.");

        if (IsPlatformAdministrator())
        {
            if (IsPlatformRole(role.Name))
            {
                throw new UnauthorizedAccessException(
                    "Platform administrator roles cannot be assigned through user administration.");
            }
        }
        else
        {
            RequireOrganizationAdministrator();
            if (role.Name != AuthRoles.OrganizationMember &&
                role.Name != AuthRoles.PlantUser)
            {
                throw new UnauthorizedAccessException(
                    "Organization administrators can only assign organization member roles.");
            }
        }

        return role;
    }

    private void RequireAdministrator()
    {
        if (!IsPlatformAdministrator() && !IsOrganizationAdministrator())
        {
            throw new UnauthorizedAccessException(
                "An authorized administrator is required.");
        }
    }

    private void RequireOrganizationAdministrator()
    {
        if (!IsOrganizationAdministrator())
        {
            throw new UnauthorizedAccessException(
                "An organization administrator is required.");
        }
    }

    private bool IsPlatformAdministrator() =>
        _currentUser.Role == AuthRoles.GovernmentSuperAdmin ||
        _currentUser.Role == AuthRoles.SuperAdmin;

    private bool IsOrganizationAdministrator() =>
        _currentUser.Role == AuthRoles.OrganizationAdmin ||
        _currentUser.Role == AuthRoles.IndustryAdmin;

    private static bool IsPlatformRole(string roleName) =>
        roleName == AuthRoles.GovernmentSuperAdmin ||
        roleName == AuthRoles.SuperAdmin;

    private static bool RequiresOrganization(string roleName) =>
        roleName == AuthRoles.OrganizationAdmin ||
        roleName == AuthRoles.OrganizationMember ||
        roleName == AuthRoles.IndustryAdmin ||
        roleName == AuthRoles.PlantUser;

    private static bool IsAdministratorRole(string roleName) =>
        roleName == AuthRoles.GovernmentSuperAdmin ||
        roleName == AuthRoles.SuperAdmin ||
        roleName == AuthRoles.OrganizationAdmin ||
        roleName == AuthRoles.IndustryAdmin;

    private async Task<bool> HasAnotherActiveAdministratorAsync(
        User user,
        string roleName,
        CancellationToken cancellationToken,
        Guid? ignoredAssignmentId = null)
    {
        var organizationAdministrator =
            roleName == AuthRoles.OrganizationAdmin ||
            roleName == AuthRoles.IndustryAdmin;
        var administratorRoles = organizationAdministrator
            ? new[] { AuthRoles.OrganizationAdmin, AuthRoles.IndustryAdmin }
            : new[] { AuthRoles.GovernmentSuperAdmin, AuthRoles.SuperAdmin };
        var assignments = _db.UserRoles.Where(userRole =>
            (userRole.UserId != user.Id ||
             (ignoredAssignmentId.HasValue &&
              userRole.Id != ignoredAssignmentId.Value)) &&
            !userRole.IsDeleted &&
            userRole.Role.IsActive &&
            !userRole.Role.IsDeleted &&
            !userRole.User.IsDeleted &&
            userRole.User.IsActive &&
            administratorRoles.Contains(userRole.Role.Name));

        if (organizationAdministrator)
        {
            assignments = assignments.Where(
                userRole => userRole.User.IndustryId == user.IndustryId);
        }

        return await assignments.AnyAsync(cancellationToken);
    }

    private void AddAudit(string action, Guid entityId, string description)
    {
        var now = _dateTimeProvider.UtcNow;
        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = _currentUser.UserId,
            Module = "UserAdministration",
            Action = action,
            EntityName = nameof(User),
            EntityId = entityId,
            Description = description,
            EventTimestamp = now,
            CreatedAt = now,
            IsSuccess = true
        });
    }

    private static UserDetailsDto MapUser(User user) =>
        new()
        {
            Id = user.Id,
            IndustryId = user.IndustryId,
            IndustryName = user.Industry?.CompanyName,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            Phone = user.Phone,
            ProfileImageUrl = user.ProfileImageUrl,
            IsActive = user.IsActive,
            EmailVerified = user.EmailVerified,
            LastLoginAt = user.LastLoginAt,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            Roles = user.UserRoles
                .Where(userRole =>
                    !userRole.IsDeleted &&
                    userRole.Role.IsActive &&
                    !userRole.Role.IsDeleted)
                .Select(userRole => userRole.Role.Name)
                .OrderBy(name => name)
                .ToList()
        };

    private static string RequireText(
        string? value,
        string parameterName,
        int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed) || trimmed.Length > maxLength)
        {
            throw new ArgumentException(
                $"A value between 1 and {maxLength} characters is required.",
                parameterName);
        }

        return trimmed;
    }

    private static void ValidatePagination(PaginationRequestDto request)
    {
        if (request.PageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PageNumber),
                "Page number must be greater than zero.");
        }

        if (request.PageSize < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PageSize),
                "Page size must be greater than zero.");
        }

        if ((long)(request.PageNumber - 1) * request.PageSize > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PageNumber),
                "The requested page is too far into the result set.");
        }

        if (request.SearchTerm?.Length > 200)
        {
            throw new ArgumentException(
                "Search term cannot exceed 200 characters.",
                nameof(request.SearchTerm));
        }
    }
}
