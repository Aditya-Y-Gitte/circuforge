using backend.DTOs.Roles;

namespace backend.Services.Roles;

public interface IRoleService
{
    Task<IReadOnlyList<RoleDto>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<RoleDto> GetByIdAsync(
        Guid roleId,
        CancellationToken cancellationToken = default);

    Task<RoleDto> CreateAsync(
        CreateRoleDto request,
        CancellationToken cancellationToken = default);

    Task<RoleDto> UpdateAsync(
        Guid roleId,
        CreateRoleDto request,
        CancellationToken cancellationToken = default);

    Task UpdateStatusAsync(
        Guid roleId,
        UpdateRoleStatusDto request,
        CancellationToken cancellationToken = default);
}
