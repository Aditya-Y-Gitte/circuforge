using backend.DTOs.Government.WasteMonitoring;

namespace backend.Services.Government;

/// <summary>
/// Provides Government waste-flow and movement monitoring.
/// </summary>
public interface IWasteMonitoringService
{
    /// <summary>
    /// Retrieves waste monitoring metrics and movements.
    /// </summary>
    Task<WasteMonitoringResponseDto> GetWasteMonitoringAsync(
            WasteMonitoringFilterDto filter);

    /// <summary>
    /// Retrieves one waste movement by its shipment identifier.
    /// </summary>
    Task<WasteMovementDetailsDto?> GetMovementDetailsAsync(
            Guid movementId);
}
