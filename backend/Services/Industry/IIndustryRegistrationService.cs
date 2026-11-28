using backend.DTOs.Industry;

namespace backend.Services.Industries;

/// <summary>
/// Defines the temporary industry-registration workflow.
///
/// Registration creates an industry together with its primary
/// plant and primary contact person in a single database
/// transaction.
///
/// This contract should eventually be replaced by the dedicated
/// registration and approval workflow described in the API backlog.
/// </summary>
public interface IIndustryRegistrationService
{
    /// <summary>
    /// Registers a new industry together with its primary plant
    /// and primary contact person.
    /// </summary>
    /// <param name="request">
    /// Company, primary plant, and primary contact information
    /// required to complete the registration.
    /// </param>
    /// <returns>
    /// A task representing the asynchronous registration operation.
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
    Task RegisterAsync(
        RegisterIndustryRequestDTO request);
}
