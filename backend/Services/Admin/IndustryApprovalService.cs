using backend.Data;
using backend.DTOs.Admin.IndustryApproval;
using backend.Services.Audit;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Admin;

public class IndustryApprovalService
    : IIndustryApprovalService
{
    private readonly ApplicationDbContext _db;
    private readonly IAuditService _auditService;

    public IndustryApprovalService(
        ApplicationDbContext db,
        IAuditService auditService)
    {
        _db = db;
        _auditService = auditService;
    }

    public async Task<List<PendingIndustryResponse>>
        GetPendingIndustriesAsync()
    {
        return await _db.Industries
            .Where(x =>
                x.Status == "PendingApproval")
            .Select(x =>
                new PendingIndustryResponse
                {
                    IndustryId = x.Id,

                    CompanyName =
                        x.CompanyName,

                    RegistrationId =
                        x.RegistrationId,

                    GSTIN =
                        x.GSTIN,

                    Status =
                        x.Status
                })
            .ToListAsync();
    }

    public async Task<IndustryApprovalDetailResponse>
        GetIndustryDetailsAsync(
            Guid industryId)
    {
        var industry =
            await _db.Industries
                .Include(x => x.Sector)
                .FirstOrDefaultAsync(x =>
                    x.Id == industryId);

        if (industry == null)
        {
            throw new Exception(
                "Industry not found");
        }

        return new IndustryApprovalDetailResponse
        {
            IndustryId =
                industry.Id,

            CompanyName =
                industry.CompanyName,

            RegistrationId =
                industry.RegistrationId,

            GSTIN =
                industry.GSTIN,

            CIN =
                industry.CIN,

            Email =
                industry.Email,

            RegisteredAddress =
                industry.RegisteredAddress,

            Status =
                industry.Status,

            SectorName =
                industry.Sector.Name
        };
    }

    public Task ApproveIndustryAsync(Guid industryId) =>
        Task.FromException(new InvalidOperationException(
            "Direct industry approval has been retired. Approve the registration application instead."));

    public async Task RejectIndustryAsync(
        Guid industryId,
        string reason)
    {
        var industry =
            await _db.Industries
                .FirstOrDefaultAsync(x =>
                    x.Id == industryId);

        if (industry == null)
        {
            throw new Exception(
                "Industry not found");
        }

        if (industry.Status !=
            "PendingApproval")
        {
            throw new Exception(
                "Only pending industries can be rejected");
        }

        industry.Status = "Rejected";

        await _db.SaveChangesAsync();

        await _auditService.LogAsync(
            module: "Industry",
            action: "Reject",
            entityName: "Industry",
            entityId: industry.Id,
            description:
                $"Industry {industry.CompanyName} rejected. Reason: {reason}");
    }
}
