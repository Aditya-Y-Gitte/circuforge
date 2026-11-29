using backend.DTOs.Common;
using backend.DTOs.Roles;
using backend.DTOs.Users;

namespace backend.Services.Users;

public interface IUserService
{
    Task<PaginationResponseDto<UserDetailsDto>> GetAllAsync(
        PaginationRequestDto request,
        CancellationToken cancellationToken = default);

    Task<UserDetailsDto> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<CreatedUserDto> CreateAsync(
        CreateUserDto request,
        CancellationToken cancellationToken = default);

    Task<UserDetailsDto> UpdateAsync(
        Guid userId,
        UpdateUserDto request,
        CancellationToken cancellationToken = default);

    Task UpdateStatusAsync(
        Guid userId,
        UpdateUserStatusDto request,
        CancellationToken cancellationToken = default);

    Task AssignRoleAsync(
        Guid userId,
        Guid roleId,
        CancellationToken cancellationToken = default);

    Task RemoveRoleAsync(
        Guid userId,
        Guid roleId,
        CancellationToken cancellationToken = default);
}
