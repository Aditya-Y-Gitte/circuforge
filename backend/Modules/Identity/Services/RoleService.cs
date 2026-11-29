using backend.Data;
using backend.DTOs.Roles;
using backend.Models.Audit;
using backend.Models.Identity;
using backend.Modules.Identity;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Roles;

public sealed class RoleService : IRoleService
{
    private static readonly HashSet<string> SystemRoleNames =
        new(StringComparer.Ordinal)
        {
            AuthRoles.GovernmentSuperAdmin,
            AuthRoles.GovernmentOfficer,
            AuthRoles.OrganizationAdmin,
            AuthRoles.OrganizationMember,
            AuthRoles.SuperAdmin,
            AuthRoles.IndustryAdmin,
            AuthRoles.PlantUser,
            AuthRoles.GovernmentUser,
            AuthRoles.ComplianceOfficer,
            AuthRoles.Viewer
        };

    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _dateTimeProvider;

    public RoleService(
        ApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider dateTimeProvider)
    {
        _db = db;
        _currentUser = currentUser;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<IReadOnlyList<RoleDto>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        RequirePlatformAdministrator();
        var roles = await _db.Roles
            .AsNoTracking()
            .Where(role => !role.IsDeleted)
            .OrderBy(role => role.Name)
            .ToListAsync(cancellationToken);
        return roles.Select(MapRole).ToList();
    }

    public async Task<RoleDto> GetByIdAsync(
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        RequirePlatformAdministrator();
        var role = await _db.Roles
            .AsNoTracking()
            .FirstOrDefaultAsync(
                candidate => candidate.Id == roleId && !candidate.IsDeleted,
                cancellationToken)
            ?? throw new KeyNotFoundException("Role was not found.");
        return MapRole(role);
    }

    public async Task<RoleDto> CreateAsync(
        CreateRoleDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequirePlatformAdministrator();
        var fields = Validate(request);
        if (SystemRoleNames.Contains(fields.Name) ||
            await _db.Roles.AnyAsync(
                role => role.Name == fields.Name,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "A role with this name already exists or is reserved.");
        }

        var now = _dateTimeProvider.UtcNow;
        var role = new Role
        {
            Id = Guid.NewGuid(),
            Name = fields.Name,
            DisplayName = fields.DisplayName,
            Description = fields.Description,
            IsActive = true,
            CreatedAt = now,
            IsDeleted = false
        };
        await _db.Roles.AddAsync(role, cancellationToken);
        AddAudit("CreateRole", role.Id, $"Created role {role.Name}.");
        await _db.SaveChangesAsync(cancellationToken);
        return MapRole(role);
    }

    public async Task<RoleDto> UpdateAsync(
        Guid roleId,
        CreateRoleDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequirePlatformAdministrator();
        var role = await GetCustomRoleAsync(roleId, cancellationToken);
        var fields = Validate(request);
        if (SystemRoleNames.Contains(fields.Name) ||
            await _db.Roles.AnyAsync(
                candidate =>
                    candidate.Id != role.Id &&
                    candidate.Name == fields.Name,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "A role with this name already exists or is reserved.");
        }

        role.Name = fields.Name;
        role.DisplayName = fields.DisplayName;
        role.Description = fields.Description;
        role.UpdatedAt = _dateTimeProvider.UtcNow;
        AddAudit("UpdateRole", role.Id, $"Updated role {role.Id}.");
        await _db.SaveChangesAsync(cancellationToken);
        return MapRole(role);
    }

    public async Task UpdateStatusAsync(
        Guid roleId,
        UpdateRoleStatusDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequirePlatformAdministrator();
        var role = await GetCustomRoleAsync(roleId, cancellationToken);
        if (role.IsActive == request.IsActive)
        {
            return;
        }

        if (!request.IsActive &&
            await _db.UserRoles.AnyAsync(
                assignment =>
                    assignment.RoleId == role.Id &&
                    !assignment.IsDeleted &&
                    !assignment.User.IsDeleted &&
                    assignment.User.IsActive,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Remove this role from active users before deactivating it.");
        }

        role.IsActive = request.IsActive;
        role.UpdatedAt = _dateTimeProvider.UtcNow;
        AddAudit(
            request.IsActive ? "ActivateRole" : "DeactivateRole",
            role.Id,
            $"Changed role {role.Name} active status to {request.IsActive}.");
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Role> GetCustomRoleAsync(
        Guid roleId,
        CancellationToken cancellationToken)
    {
        if (roleId == Guid.Empty)
        {
            throw new ArgumentException("Role identifier is required.", nameof(roleId));
        }

        var role = await _db.Roles.FirstOrDefaultAsync(
                candidate => candidate.Id == roleId && !candidate.IsDeleted,
                cancellationToken)
            ?? throw new KeyNotFoundException("Role was not found.");
        if (SystemRoleNames.Contains(role.Name))
        {
            throw new InvalidOperationException(
                "Built-in authorization roles cannot be modified.");
        }

        return role;
    }

    private static (string Name, string DisplayName, string? Description) Validate(
        CreateRoleDto request)
    {
        var name = request.Name?.Trim().ToUpperInvariant();
        var displayName = request.DisplayName?.Trim();
        var description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description.Trim();

        if (string.IsNullOrWhiteSpace(name) ||
            name.Length > 50 ||
            name.Any(character =>
                !(character is >= 'A' and <= 'Z') &&
                !(character is >= '0' and <= '9') &&
                character != '_'))
        {
            throw new ArgumentException(
                "Role name must contain only letters, numbers, and underscores and be at most 50 characters.",
                nameof(request));
        }

        if (string.IsNullOrWhiteSpace(displayName) || displayName.Length > 100)
        {
            throw new ArgumentException(
                "Role display name is required and cannot exceed 100 characters.",
                nameof(request));
        }

        if (description?.Length > 500)
        {
            throw new ArgumentException(
                "Role description cannot exceed 500 characters.",
                nameof(request));
        }

        return (name, displayName, description);
    }

    private bool IsPlatformAdministrator() =>
        _currentUser.Role == AuthRoles.GovernmentSuperAdmin ||
        _currentUser.Role == AuthRoles.SuperAdmin;

    private void RequirePlatformAdministrator()
    {
        if (!IsPlatformAdministrator())
        {
            throw new UnauthorizedAccessException(
                "A platform administrator is required.");
        }
    }

    private void AddAudit(string action, Guid entityId, string description)
    {
        var now = _dateTimeProvider.UtcNow;
        _db.AuditLogs.Add(new AuditLog
        {
            Id = Guid.NewGuid(),
            UserId = _currentUser.UserId,
            Module = "RoleAdministration",
            Action = action,
            EntityName = nameof(Role),
            EntityId = entityId,
            Description = description,
            EventTimestamp = now,
            CreatedAt = now,
            IsSuccess = true
        });
    }

    private static RoleDto MapRole(Role role) =>
        new()
        {
            Id = role.Id,
            Name = role.Name,
            DisplayName = role.DisplayName,
            Description = role.Description,
            IsActive = role.IsActive
        };
}
