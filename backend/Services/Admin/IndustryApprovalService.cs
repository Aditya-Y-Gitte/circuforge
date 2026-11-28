using backend.Data;
using backend.DTOs.Admin.IndustryApproval;
using backend.Helpers;
using backend.Models.Identity;
using backend.Security;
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

    public async Task ApproveIndustryAsync(
        Guid industryId)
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
                "Only pending industries can be approved");
        }

        var role =
            await _db.Roles
                .FirstOrDefaultAsync(x =>
                    x.Name == AuthRoles.OrganizationAdmin);

        if (role == null)
        {
            throw new Exception(
                "ORGANIZATION_ADMIN role not found");
        }

        var contact =
            await _db.ContactPersons
                .FirstOrDefaultAsync(x =>
                    x.IndustryId == industry.Id
                    && x.IsPrimary);

        var existingUser =
            await _db.Users
                .FirstOrDefaultAsync(x =>
                    x.Email == industry.Email);

        if (existingUser != null)
        {
            throw new Exception(
                "User already exists");
        }

        industry.Status = "Active";

        var user = new User
        {
            IndustryId = industry.Id,

            FirstName =
                contact?.FullName ?? "Admin",

            LastName = "",

            Email = industry.Email,

            PasswordHash =
                PasswordHelper.HashPassword(
                    "Circuforge@123"),

            IsActive = true,

            EmailVerified = false
        };

        _db.Users.Add(user);

        await _db.SaveChangesAsync();

        var userRole = new UserRole
        {
            UserId = user.Id,
            RoleId = role.Id
        };

        _db.UserRoles.Add(userRole);

        await _db.SaveChangesAsync();

        await _auditService.LogAsync(
            module: "Industry",
            action: "Approve",
            entityName: "Industry",
            entityId: industry.Id,
            description:
                $"Industry {industry.CompanyName} approved");
    }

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
