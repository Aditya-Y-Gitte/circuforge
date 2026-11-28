using backend.DTOs.Admin.IndustryApproval;

namespace backend.Services.Admin;

public interface IIndustryApprovalService
{
    Task<List<PendingIndustryResponse>>
        GetPendingIndustriesAsync();
    Task<IndustryApprovalDetailResponse>
    GetIndustryDetailsAsync(Guid industryId);

    Task ApproveIndustryAsync(
    Guid industryId);

    Task RejectIndustryAsync(
    Guid industryId,
    string reason);
}