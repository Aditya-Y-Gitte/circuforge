using backend.DTOs.Plants;

namespace backend.Services.Government;

public interface IFacilityVerificationService
{
    Task<PlantDto> VerifyAsync(
        Guid plantId,
        string? notes,
        CancellationToken cancellationToken = default);

    Task<PlantDto> RejectAsync(
        Guid plantId,
        string? notes,
        CancellationToken cancellationToken = default);
}
