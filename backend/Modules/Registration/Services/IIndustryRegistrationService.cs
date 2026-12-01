using backend.DTOs.Industry;
using backend.DTOs.Masters.Sectors;

namespace backend.Modules.Registration.Services;

/// <summary>
/// Defines the public pre-approval registration-application workflow.
/// </summary>
public interface IIndustryRegistrationService
{
    /// <summary>
    /// Lists only sectors accepted by the public registration workflow.
    /// </summary>
    Task<IReadOnlyList<SectorDto>> GetAvailableSectorsAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Submits an application without creating an operational industry,
    /// plant, or contact person.
    /// </summary>
    /// <param name="request">
    /// Company, primary plant, and primary contact information required for
    /// the application.
    /// </param>
    /// <returns>
    /// The application reference and one-time tracking secret.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the registration request is null.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when required registration information is missing
    /// or contains an invalid value.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when the selected sector is not available for Phase 1,
    /// or required registration information is invalid.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when an open application or active operational record already
    /// uses the GSTIN, CIN, or plant code, or registration cannot be saved.
    /// </exception>
    Task<IndustryRegistrationResponseDto> RegisterAsync(
        RegisterIndustryRequestDTO request);

    /// <summary>
    /// Retrieves the limited public status of an application after verifying
    /// its tracking secret.
    /// </summary>
    Task<RegistrationTrackingResponseDto> TrackAsync(
        RegistrationTrackingRequestDto request);
}
