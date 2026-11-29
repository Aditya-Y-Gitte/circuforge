using backend.Modules.Registration.Contracts;
using backend.DTOs.Common;

namespace backend.Modules.Registration.Services;

/// <summary>
/// Manages government review of pre-approval registration applications.
/// </summary>
public interface IRegistrationApplicationReviewService
{
    Task<IReadOnlyList<RegistrationApplicationQueueItemDto>> GetQueueAsync(
        PaginationRequestDto request);
    Task<RegistrationApplicationDetailDto> GetDetailAsync(Guid applicationId);
    Task<RegistrationApplicationDetailDto> StartReviewAsync(Guid applicationId);
    Task<RegistrationApplicationDetailDto> RequestInformationAsync(
        Guid applicationId,
        RequestRegistrationInformationDto request);
    Task<RegistrationApplicationApprovalDto> ApproveAsync(Guid applicationId);
    Task<RegistrationApplicationDetailDto> RejectAsync(
        Guid applicationId,
        RejectRegistrationApplicationDto request);
    Task<IReadOnlyList<RegistrationApplicationHistoryItemDto>> GetHistoryAsync(
        Guid applicationId);
}
