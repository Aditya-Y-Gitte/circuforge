using System.Security.Cryptography;
using backend.Configuration;
using backend.Data;
using backend.DTOs.Auth;
using backend.DTOs.Common;
using backend.Models.Audit;
using backend.Models.Identity;
using backend.Modules.Identity;
using backend.Services.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace backend.Services.Auth;

/// <summary>
/// Implements authentication, account lockout, role-scoped JWT sessions,
/// refresh-token rotation, logout, and password lifecycle operations.
/// </summary>
public sealed class AuthService : IAuthService
{
    private const int MaximumFailedLoginAttempts = 5;

    private static readonly TimeSpan LockoutDuration =
        TimeSpan.FromMinutes(15);

    private static readonly TimeSpan PasswordResetLifetime =
        TimeSpan.FromMinutes(30);

    private readonly ApplicationDbContext _context;
    private readonly IJwtService _jwtService;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IPasswordPolicyService _passwordPolicy;
    private readonly ICurrentUserService _currentUserService;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly JwtOptions _jwtOptions;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<AuthService> _logger;

    /// <summary>
    /// Initializes the authentication service.
    /// </summary>
    public AuthService(
        ApplicationDbContext context,
        IJwtService jwtService,
        IPasswordHasher<User> passwordHasher,
        IPasswordPolicyService passwordPolicy,
        ICurrentUserService currentUserService,
        IDateTimeProvider dateTimeProvider,
        IOptions<JwtOptions> jwtOptions,
        IHttpContextAccessor httpContextAccessor,
        ILogger<AuthService> logger)
    {
        _context = context
            ?? throw new ArgumentNullException(nameof(context));

        _jwtService = jwtService
            ?? throw new ArgumentNullException(nameof(jwtService));

        _passwordHasher = passwordHasher
            ?? throw new ArgumentNullException(nameof(passwordHasher));

        _passwordPolicy = passwordPolicy
            ?? throw new ArgumentNullException(nameof(passwordPolicy));

        _currentUserService = currentUserService
            ?? throw new ArgumentNullException(nameof(currentUserService));

        _dateTimeProvider = dateTimeProvider
            ?? throw new ArgumentNullException(nameof(dateTimeProvider));

        _jwtOptions = jwtOptions?.Value
            ?? throw new ArgumentNullException(nameof(jwtOptions));

        _httpContextAccessor = httpContextAccessor
            ?? throw new ArgumentNullException(nameof(httpContextAccessor));

        _logger = logger
            ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<LoginResponseDto> LoginAsync(
        LoginRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        RequireText(dto.Email, nameof(dto.Email));
        RequireText(dto.Password, nameof(dto.Password));
        RequireText(dto.Role, nameof(dto.Role));

        var normalizedEmail = NormalizeEmail(dto.Email);
        var selectedRole = dto.Role.Trim().ToUpperInvariant();
        var utcNow = _dateTimeProvider.UtcNow;

        var user = await _context.Users
            .Include(user => user.UserRoles
                .Where(userRole => !userRole.IsDeleted))
            .ThenInclude(userRole => userRole.Role)
            .FirstOrDefaultAsync(
                user =>
                    !user.IsDeleted &&
                    user.Email.ToLower() == normalizedEmail,
                cancellationToken);

        if (user is null)
        {
            _logger.LogWarning(
                "Login failed for an unknown account.");

            throw InvalidCredentials();
        }

        if (!user.IsActive)
        {
            _logger.LogWarning(
                "Login blocked for inactive user {UserId}.",
                user.Id);

            throw InvalidCredentials();
        }

        if (user.LockoutEnd.HasValue &&
            user.LockoutEnd.Value > utcNow)
        {
            _logger.LogWarning(
                "Login blocked because user {UserId} is locked out.",
                user.Id);

            throw new UnauthorizedAccessException(
                "The account is temporarily locked. Try again later.");
        }

        var verificationResult =
            _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                dto.Password);

        if (verificationResult ==
            PasswordVerificationResult.Failed)
        {
            await RecordFailedLoginAsync(
                user,
                utcNow,
                cancellationToken);

            throw InvalidCredentials();
        }

        var roleAssignment = user.UserRoles.FirstOrDefault(
            userRole =>
                !userRole.IsDeleted &&
                !userRole.Role.IsDeleted &&
                userRole.Role.IsActive &&
                string.Equals(
                    userRole.Role.Name,
                    selectedRole,
                    StringComparison.OrdinalIgnoreCase));

        if (roleAssignment is null)
        {
            _logger.LogWarning(
                "User {UserId} attempted to select an unassigned role {Role}.",
                user.Id,
                selectedRole);

            throw new UnauthorizedAccessException(
                "The selected role is not assigned to this account.");
        }

        if (RequiresIndustry(selectedRole) &&
            !user.IndustryId.HasValue)
        {
            throw new UnauthorizedAccessException(
                "The selected role requires an associated industry.");
        }

        if (verificationResult ==
            PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash =
                _passwordHasher.HashPassword(
                    user,
                    dto.Password);
        }

        ResetLockout(user);
        user.LastLoginAt = utcNow;
        user.UpdatedAt = utcNow;

        var accessExpiresAt = utcNow.AddMinutes(
            _jwtOptions.AccessTokenMinutes);

        var refreshExpiresAt = utcNow.AddDays(
            dto.RememberMe
                ? _jwtOptions.RememberMeRefreshTokenDays
                : _jwtOptions.RefreshTokenDays);

        var rawRefreshToken =
            _jwtService.GenerateRefreshToken();

        var refreshToken = CreateRefreshToken(
            user,
            selectedRole,
            rawRefreshToken,
            refreshExpiresAt,
            utcNow);

        await _context.RefreshTokens.AddAsync(
            refreshToken,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "User {UserId} authenticated successfully with role {Role}.",
            user.Id,
            selectedRole);

        return new LoginResponseDto
        {
            Success = true,
            AccessToken = _jwtService.GenerateAccessToken(
                user,
                selectedRole,
                accessExpiresAt),
            RefreshToken = rawRefreshToken,
            ExpiresIn = GetAccessTokenLifetimeSeconds(),
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = selectedRole,
            OrganizationId = user.IndustryId,
            Dashboard = GetDashboard(selectedRole)
        };
    }

    /// <inheritdoc />
    public async Task<RefreshTokenResponseDto> RefreshTokenAsync(
        RefreshTokenDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        RequireText(dto.RefreshToken, nameof(dto.RefreshToken));

        var utcNow = _dateTimeProvider.UtcNow;
        var presentedHash =
            _jwtService.HashToken(dto.RefreshToken);

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        var currentToken = await _context.RefreshTokens
            .Include(token => token.User)
            .ThenInclude(user => user.UserRoles
                .Where(userRole => !userRole.IsDeleted))
            .ThenInclude(userRole => userRole.Role)
            .FirstOrDefaultAsync(
                token =>
                    token.TokenHash == presentedHash &&
                    !token.IsDeleted,
                cancellationToken)
            ?? throw new UnauthorizedAccessException(
                "The refresh token is invalid.");

        if (currentToken.IsRevoked)
        {
            await RevokeAllActiveSessionsAsync(
                currentToken.UserId,
                "ReuseDetected",
                utcNow,
                cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogWarning(
                "Refresh-token reuse detected for user {UserId}.",
                currentToken.UserId);

            throw new UnauthorizedAccessException(
                "The refresh token is invalid.");
        }

        if (currentToken.ExpiresAt <= utcNow ||
            currentToken.User.IsDeleted ||
            !currentToken.User.IsActive)
        {
            throw new UnauthorizedAccessException(
                "The refresh token is invalid or expired.");
        }

        var roleStillAssigned =
            currentToken.User.UserRoles.Any(
                userRole =>
                    !userRole.IsDeleted &&
                    !userRole.Role.IsDeleted &&
                    userRole.Role.IsActive &&
                    string.Equals(
                        userRole.Role.Name,
                        currentToken.Role,
                        StringComparison.OrdinalIgnoreCase));

        if (!roleStillAssigned)
        {
            currentToken.RevokedAt = utcNow;
            currentToken.RevocationReason = "RoleRemoved";
            currentToken.UpdatedAt = utcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            throw new UnauthorizedAccessException(
                "The session role is no longer assigned.");
        }

        if (RequiresIndustry(currentToken.Role) &&
            !currentToken.User.IndustryId.HasValue)
        {
            currentToken.RevokedAt = utcNow;
            currentToken.RevocationReason = "IndustryRemoved";
            currentToken.UpdatedAt = utcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            throw new UnauthorizedAccessException(
                "The session is no longer valid.");
        }

        var replacementRawToken =
            _jwtService.GenerateRefreshToken();

        var replacementHash =
            _jwtService.HashToken(replacementRawToken);

        // Preserve the original session's absolute expiration.
        // Rotation must not extend a session indefinitely.
        var replacementExpiresAt = currentToken.ExpiresAt;

        var replacement = CreateRefreshToken(
            currentToken.User,
            currentToken.Role,
            replacementRawToken,
            replacementExpiresAt,
            utcNow);

        currentToken.LastUsedAt = utcNow;
        currentToken.RevokedAt = utcNow;
        currentToken.RevocationReason = "Rotation";
        currentToken.ReplacedByTokenHash = replacementHash;
        currentToken.UpdatedAt = utcNow;

        await _context.RefreshTokens.AddAsync(
            replacement,
            cancellationToken);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            _logger.LogWarning(
                exception,
                "Concurrent refresh-token rotation rejected for user {UserId}.",
                currentToken.UserId);

            throw new UnauthorizedAccessException(
                "The refresh token is invalid.",
                exception);
        }

        var accessExpiresAt = utcNow.AddMinutes(
            _jwtOptions.AccessTokenMinutes);

        _logger.LogInformation(
            "Session rotated for user {UserId}.",
            currentToken.UserId);

        return new RefreshTokenResponseDto
        {
            AccessToken = _jwtService.GenerateAccessToken(
                currentToken.User,
                currentToken.Role,
                accessExpiresAt),
            RefreshToken = replacementRawToken,
            ExpiresIn = GetAccessTokenLifetimeSeconds()
        };
    }

    /// <inheritdoc />
    public async Task<OperationResultDto> LogoutAsync(
        RefreshTokenDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        RequireText(dto.RefreshToken, nameof(dto.RefreshToken));

        var tokenHash =
            _jwtService.HashToken(dto.RefreshToken);

        var token = await _context.RefreshTokens
            .FirstOrDefaultAsync(
                refreshToken =>
                    refreshToken.TokenHash == tokenHash &&
                    !refreshToken.IsDeleted,
                cancellationToken);

        if (token is not null && !token.IsRevoked)
        {
            var utcNow = _dateTimeProvider.UtcNow;

            token.RevokedAt = utcNow;
            token.RevocationReason = "Logout";
            token.UpdatedAt = utcNow;

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Session logged out for user {UserId}.",
                token.UserId);
        }

        return Success("The session has been logged out.");
    }

    /// <inheritdoc />
    public async Task<OperationResultDto> ForgotPasswordAsync(
        ForgotPasswordDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        RequireText(dto.Email, nameof(dto.Email));

        cancellationToken.ThrowIfCancellationRequested();
        return Success(
            "For account security, password-reset codes are issued by your organization administrator. Contact your administrator or platform support.");
    }

    /// <inheritdoc />
    public async Task<AdministrativePasswordResetDto>
        IssueAdministrativePasswordResetAsync(
            Guid targetUserId,
            CancellationToken cancellationToken = default)
    {
        if (targetUserId == Guid.Empty)
            throw new ArgumentException(
                "User identifier is required.",
                nameof(targetUserId));
        if (!_currentUserService.IsAuthenticated)
            throw new UnauthorizedAccessException(
                "An authenticated administrator is required.");

        var role = _currentUserService.Role;
        var isPlatformAdministrator =
            role.Equals(AuthRoles.SuperAdmin, StringComparison.OrdinalIgnoreCase) ||
            role.Equals(AuthRoles.GovernmentSuperAdmin, StringComparison.OrdinalIgnoreCase);
        var isOrganizationAdministrator =
            role.Equals(AuthRoles.OrganizationAdmin, StringComparison.OrdinalIgnoreCase) ||
            role.Equals(AuthRoles.IndustryAdmin, StringComparison.OrdinalIgnoreCase);

        if (!isPlatformAdministrator && !isOrganizationAdministrator)
            throw new UnauthorizedAccessException(
                "Only an organization or platform administrator can issue a reset code.");

        if (targetUserId == _currentUserService.UserId)
            throw new InvalidOperationException(
                "Administrators cannot issue a reset code for their own account.");

        var target = await _context.Users
            .FirstOrDefaultAsync(
                user => user.Id == targetUserId &&
                        !user.IsDeleted &&
                        user.IsActive,
                cancellationToken)
            ?? throw new KeyNotFoundException("User was not found.");

        if (isOrganizationAdministrator &&
            (!_currentUserService.IndustryId.HasValue ||
             target.IndustryId != _currentUserService.IndustryId))
        {
            throw new KeyNotFoundException("User was not found.");
        }

        var utcNow = _dateTimeProvider.UtcNow;
        var resetTokens = await _context.PasswordResetTokens
            .Where(token =>
                token.UserId == target.Id &&
                !token.IsDeleted &&
                !token.UsedAt.HasValue &&
                !token.RevokedAt.HasValue &&
                token.ExpiresAt > utcNow)
            .ToListAsync(cancellationToken);
        foreach (var token in resetTokens)
        {
            token.RevokedAt = utcNow;
            token.RevocationReason = "AdminReissued";
            token.UpdatedAt = utcNow;
        }

        var rawToken = Convert.ToHexString(
            RandomNumberGenerator.GetBytes(32));
        var expiresAt = utcNow.Add(PasswordResetLifetime);
        _context.PasswordResetTokens.Add(new PasswordResetToken
        {
            Id = Guid.NewGuid(),
            UserId = target.Id,
            TokenHash = _jwtService.HashToken(rawToken),
            ExpiresAt = expiresAt,
            IpAddress = GetRemoteIpAddress(),
            UserAgent = GetUserAgent(),
            CreatedAt = utcNow,
            IsDeleted = false
        });
        _context.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = _currentUserService.UserId,
            Module = "Authentication",
            Action = "IssueAdministrativePasswordReset",
            EntityName = nameof(User),
            EntityId = target.Id,
            Description = "An administrator issued a short-lived password-reset code.",
            EventTimestamp = utcNow,
            CreatedAt = utcNow,
            IsSuccess = true
        });

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogWarning(
            "Administrator {AdministratorUserId} issued a password-reset code for user {TargetUserId}.",
            _currentUserService.UserId,
            target.Id);

        return new AdministrativePasswordResetDto
        {
            UserId = target.Id,
            ResetCode = rawToken,
            ExpiresAt = expiresAt
        };
    }

    /// <inheritdoc />
    public async Task<OperationResultDto> ResetPasswordAsync(
        ResetPasswordDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        RequireText(dto.Email, nameof(dto.Email));
        RequireText(dto.Token, nameof(dto.Token));
        ValidateNewPassword(
            dto.NewPassword,
            dto.ConfirmPassword);

        var normalizedEmail = NormalizeEmail(dto.Email);
        var tokenHash = _jwtService.HashToken(dto.Token);
        var utcNow = _dateTimeProvider.UtcNow;

        var resetToken = await _context
            .Set<PasswordResetToken>()
            .Include(token => token.User)
            .FirstOrDefaultAsync(
                token =>
                    token.TokenHash == tokenHash &&
                    !token.IsDeleted &&
                    token.User.Email.ToLower() == normalizedEmail,
                cancellationToken)
            ?? throw new UnauthorizedAccessException(
                "The password-reset token is invalid.");

        if (resetToken.IsUsed ||
            resetToken.IsRevoked ||
            resetToken.ExpiresAt <= utcNow)
        {
            throw new UnauthorizedAccessException(
                "The password-reset token is invalid or expired.");
        }

        if (resetToken.User.IsDeleted ||
            !resetToken.User.IsActive)
        {
            throw new UnauthorizedAccessException(
                "The password-reset token is invalid.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        resetToken.User.PasswordHash =
            _passwordHasher.HashPassword(
                resetToken.User,
                dto.NewPassword);

        ResetLockout(resetToken.User);
        resetToken.User.UpdatedAt = utcNow;

        resetToken.UsedAt = utcNow;
        resetToken.UpdatedAt = utcNow;

        await RevokeAllActiveSessionsAsync(
            resetToken.UserId,
            "PasswordReset",
            utcNow,
            cancellationToken);

        await RevokeOtherResetTokensAsync(
            resetToken.UserId,
            resetToken.Id,
            utcNow,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Password reset completed for user {UserId}.",
            resetToken.UserId);

        return Success("Password updated successfully.");
    }

    /// <inheritdoc />
    public async Task<OperationResultDto> ChangePasswordAsync(
        ChangePasswordDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);

        RequireText(
            dto.CurrentPassword,
            nameof(dto.CurrentPassword));

        ValidateNewPassword(
            dto.NewPassword,
            dto.ConfirmPassword);

        var userId = RequireCurrentUserId();

        var user = await _context.Users
            .FirstOrDefaultAsync(
                currentUser =>
                    currentUser.Id == userId &&
                    !currentUser.IsDeleted &&
                    currentUser.IsActive,
                cancellationToken)
            ?? throw new KeyNotFoundException(
                "The current user was not found.");

        var currentPasswordResult =
            _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                dto.CurrentPassword);

        if (currentPasswordResult ==
            PasswordVerificationResult.Failed)
        {
            throw new UnauthorizedAccessException(
                "The current password is incorrect.");
        }

        var newPasswordResult =
            _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                dto.NewPassword);

        if (newPasswordResult !=
            PasswordVerificationResult.Failed)
        {
            throw new ArgumentException(
                "The new password must be different from " +
                "the current password.",
                nameof(dto.NewPassword));
        }

        var utcNow = _dateTimeProvider.UtcNow;

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        user.PasswordHash =
            _passwordHasher.HashPassword(
                user,
                dto.NewPassword);

        ResetLockout(user);
        user.UpdatedAt = utcNow;

        await RevokeAllActiveSessionsAsync(
            user.Id,
            "PasswordChanged",
            utcNow,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Password changed for user {UserId}.",
            user.Id);

        return Success(
            "Password changed successfully. " +
            "Sign in again on all devices.");
    }

    /// <inheritdoc />
    public async Task<CurrentUserDto> GetCurrentUserAsync(
        CancellationToken cancellationToken = default)
    {
        var userId = RequireCurrentUserId();
        var selectedRole = _currentUserService.Role;

        if (string.IsNullOrWhiteSpace(selectedRole))
        {
            throw new UnauthorizedAccessException(
                "The current session role is missing.");
        }

        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(
                currentUser =>
                    currentUser.Id == userId &&
                    !currentUser.IsDeleted &&
                    currentUser.IsActive,
                cancellationToken)
            ?? throw new KeyNotFoundException(
                "The current user was not found.");

        return new CurrentUserDto
        {
            UserId = user.Id,
            Email = user.Email,
            FullName = user.FullName,
            Role = selectedRole,
            OrganizationId = user.IndustryId
        };
    }

    private async Task RecordFailedLoginAsync(
        User user,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        user.FailedLoginAttempts++;
        user.LastFailedLoginAt = utcNow;

        if (user.FailedLoginAttempts >=
            MaximumFailedLoginAttempts)
        {
            user.LockoutEnd = utcNow.Add(LockoutDuration);

            _logger.LogWarning(
                "User {UserId} was locked out after failed logins.",
                user.Id);
        }
        else
        {
            _logger.LogWarning(
                "Invalid password supplied for user {UserId}.",
                user.Id);
        }

        user.UpdatedAt = utcNow;
        await _context.SaveChangesAsync(cancellationToken);
    }

    private RefreshToken CreateRefreshToken(
        User user,
        string role,
        string rawToken,
        DateTime expiresAt,
        DateTime utcNow)
    {
        return new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = _jwtService.HashToken(rawToken),
            Role = role.Trim().ToUpperInvariant(),
            ExpiresAt = expiresAt,
            DeviceInfo = GetUserAgent(),
            IpAddress = GetRemoteIpAddress(),
            CreatedAt = utcNow,
            IsDeleted = false
        };
    }

    private async Task RevokeAllActiveSessionsAsync(
        Guid userId,
        string reason,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var tokens = await _context.RefreshTokens
            .Where(token =>
                token.UserId == userId &&
                !token.IsDeleted &&
                !token.RevokedAt.HasValue &&
                token.ExpiresAt > utcNow)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
        {
            token.RevokedAt = utcNow;
            token.RevocationReason = reason;
            token.UpdatedAt = utcNow;
        }
    }

    private async Task RevokeOtherResetTokensAsync(
        Guid userId,
        Guid usedTokenId,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        var tokens = await _context
            .Set<PasswordResetToken>()
            .Where(token =>
                token.UserId == userId &&
                token.Id != usedTokenId &&
                !token.IsDeleted &&
                !token.UsedAt.HasValue &&
                !token.RevokedAt.HasValue)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
        {
            token.RevokedAt = utcNow;
            token.RevocationReason = "PasswordReset";
            token.UpdatedAt = utcNow;
        }
    }

    private void ValidateNewPassword(
        string password,
        string confirmation)
    {
        _passwordPolicy.Validate(password);

        if (!string.Equals(
                password,
                confirmation,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "New password and confirmation do not match.",
                nameof(confirmation));
        }
    }

    private Guid RequireCurrentUserId()
    {
        if (!_currentUserService.IsAuthenticated)
        {
            throw new UnauthorizedAccessException(
                "The current request is not authenticated.");
        }

        var userId = _currentUserService.UserId;

        if (userId == Guid.Empty)
        {
            throw new UnauthorizedAccessException(
                "The authenticated request does not contain " +
                "a valid user identifier.");
        }

        return userId;
    }

    private string? GetRemoteIpAddress()
    {
        return _httpContextAccessor
            .HttpContext?
            .Connection
            .RemoteIpAddress?
            .ToString();
    }

    private string? GetUserAgent()
    {
        var value = _httpContextAccessor
            .HttpContext?
            .Request
            .Headers
            .UserAgent
            .ToString();

        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Length <= 500
            ? value
            : value[..500];
    }

    private int GetAccessTokenLifetimeSeconds()
    {
        return checked(
            (int)TimeSpan
                .FromMinutes(_jwtOptions.AccessTokenMinutes)
                .TotalSeconds);
    }

    private static void ResetLockout(User user)
    {
        user.FailedLoginAttempts = 0;
        user.LastFailedLoginAt = null;
        user.LockoutEnd = null;
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    private static bool RequiresIndustry(string role)
    {
        return role is
            AuthRoles.OrganizationAdmin or
            AuthRoles.OrganizationMember or
            AuthRoles.IndustryAdmin or
            AuthRoles.PlantUser or
            AuthRoles.ComplianceOfficer or
            AuthRoles.Viewer;
    }

    private static string GetDashboard(string role)
    {
        return role switch
        {
            AuthRoles.GovernmentSuperAdmin =>
                "/admin/dashboard",

            AuthRoles.GovernmentOfficer =>
                "/government/dashboard",

            AuthRoles.OrganizationAdmin =>
                "/industry/dashboard",

            AuthRoles.OrganizationMember =>
                "/industry/dashboard",

            AuthRoles.SuperAdmin =>
                "/admin/dashboard",

            AuthRoles.GovernmentUser =>
                "/government/dashboard",

            AuthRoles.IndustryAdmin =>
                "/industry/dashboard",

            AuthRoles.PlantUser =>
                "/industry/dashboard",

            AuthRoles.ComplianceOfficer =>
                "/industry/compliance",

            AuthRoles.Viewer =>
                "/industry/dashboard",

            _ => throw new InvalidOperationException(
                "The selected role has no dashboard mapping.")
        };
    }

    private static UnauthorizedAccessException
        InvalidCredentials()
    {
        return new UnauthorizedAccessException(
            "Invalid email, password, or role.");
    }

    private static OperationResultDto Success(
        string message)
    {
        return new OperationResultDto
        {
            Success = true,
            Message = message
        };
    }

    private static void RequireText(
        string? value,
        string propertyName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                $"{propertyName} is required.",
                propertyName);
        }
    }
}
