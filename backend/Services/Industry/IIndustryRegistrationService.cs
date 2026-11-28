using backend.DTOs.Industry;

namespace backend.Services.Industries;

/// <summary>
/// Defines the public pre-approval registration-application workflow.
/// </summary>
public interface IIndustryRegistrationService
{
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
    /// Thrown when an active
    /// industry already uses the GSTIN or CIN, an active plant
    /// already uses the plant code, or registration cannot be saved.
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
