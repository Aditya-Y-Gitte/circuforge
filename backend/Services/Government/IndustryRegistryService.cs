using backend.Data;
using backend.DTOs.Government.IndustryRegistry;
using backend.Enums;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Government;

public sealed class IndustryRegistryService : IIndustryRegistryService
{
    private readonly ApplicationDbContext _db;
    private readonly IGovernmentAccessGuard _guard;

    public IndustryRegistryService(ApplicationDbContext db, IGovernmentAccessGuard guard)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _guard = guard ?? throw new ArgumentNullException(nameof(guard));
    }

    public async Task<IndustryRegistryResponseDto> GetIndustriesAsync(IndustryRegistryFilterDto filter)
    {
        _guard.RequireGovernmentUser();
        filter ??= new IndustryRegistryFilterDto();

        var query = _db.Industries.AsNoTracking().Where(x => !x.IsDeleted);
        if (!string.IsNullOrWhiteSpace(filter.SearchText))
        {
            var s = $"%{filter.SearchText.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.CompanyName, s) ||
                                     EF.Functions.ILike(x.RegistrationId, s) ||
                                     EF.Functions.ILike(x.GSTIN, s));
        }
        if (!string.IsNullOrWhiteSpace(filter.Sector))
            query = query.Where(x => EF.Functions.ILike(x.Sector.Name, filter.Sector.Trim()));
        if (!string.IsNullOrWhiteSpace(filter.State))
        {
            var state = filter.State.Trim();
            query = query.Where(x => x.Plants.Any(p =>
                !p.IsDeleted &&
                p.Location != null &&
                EF.Functions.ILike(p.Location.State, state)));
        }
        if (!string.IsNullOrWhiteSpace(filter.Status))
            query = query.Where(x => EF.Functions.ILike(x.Status, filter.Status.Trim()));

        var rows = await query.Select(x => new IndustryRegistryDto
        {
            IndustryId = x.Id,
            CompanyName = x.CompanyName,
            RegistrationId = x.RegistrationId,
            GSTIN = x.GSTIN,
            SectorName = x.Sector.Name,
            State = x.Plants.Where(p => !p.IsDeleted && p.Location != null)
                .OrderByDescending(p => p.IsPrimary)
                .Select(p => p.Location!.State)
                .FirstOrDefault() ?? "Unspecified",
            PlantCount = x.Plants.Count(p => !p.IsDeleted),
            WasteListingCount = x.Plants.Where(p => !p.IsDeleted)
                .SelectMany(p => _db.WasteInventories.Where(w => !w.IsDeleted && w.PlantId == p.Id))
                .SelectMany(w => w.MarketplaceListings.Where(l => !l.IsDeleted)).Count(),
            CompliancePercentage = 0,
            Status = x.Status
        }).OrderBy(x => x.CompanyName).ToListAsync();

        // Compute compliance score without client-side unsupported query composition.
        foreach (var row in rows)
        {
            var reviewed = await _db.ComplianceSubmissions.AsNoTracking()
                .CountAsync(x => !x.IsDeleted && x.IndustryId == row.IndustryId &&
                    x.Status != "Draft" && x.Status != "Submitted");
            var approved = await _db.ComplianceSubmissions.AsNoTracking()
                .CountAsync(x => !x.IsDeleted && x.IndustryId == row.IndustryId && x.Status == "Approved");
            row.CompliancePercentage = reviewed == 0 ? 0 : Math.Round(approved * 100m / reviewed, 2);
        }

        if (!string.IsNullOrWhiteSpace(filter.ComplianceBand))
        {
            rows = filter.ComplianceBand.Trim().ToUpperInvariant() switch
            {
                "HIGH" => rows.Where(x => x.CompliancePercentage >= 80).ToList(),
                "MEDIUM" => rows.Where(x => x.CompliancePercentage >= 50 && x.CompliancePercentage < 80).ToList(),
                "LOW" => rows.Where(x => x.CompliancePercentage < 50).ToList(),
                _ => throw new ArgumentException("ComplianceBand must be High, Medium, or Low.")
            };
        }

        return new IndustryRegistryResponseDto
        {
            Metrics = new IndustryRegistryMetricsDto
            {
                RegisteredIndustries = await _db.Industries.AsNoTracking().CountAsync(x => !x.IsDeleted),
                RegisteredPlants = await _db.Plants.AsNoTracking().CountAsync(x => !x.IsDeleted),
                ActiveIndustries = await _db.Industries.AsNoTracking().CountAsync(x => !x.IsDeleted && x.Status == "Active"),
                IndustriesUnderReview = await _db.Industries.AsNoTracking().CountAsync(x => !x.IsDeleted && x.Status == "PendingApproval")
            },
            Industries = rows,
            SectorAnalytics = await _db.Industries.AsNoTracking().Where(x => !x.IsDeleted)
                .GroupBy(x => x.Sector.Name)
                .Select(g => new IndustrySectorAnalyticsDto { SectorName = g.Key, IndustryCount = g.Count() })
                .OrderByDescending(x => x.IndustryCount).ToListAsync(),
            StateAnalytics = await _db.Plants.AsNoTracking()
                .Where(p => !p.IsDeleted && !p.Industry.IsDeleted && p.Location != null)
                .GroupBy(p => p.Location!.State)
                .Select(g => new IndustryStateAnalyticsDto
                {
                    StateName = g.Key,
                    IndustryCount = g.Select(p => p.IndustryId).Distinct().Count()
                })
                .OrderByDescending(x => x.IndustryCount)
                .ThenBy(x => x.StateName)
                .ToListAsync()
        };
    }

    public async Task<IndustryRegistryDetailsDto?> GetIndustryDetailsAsync(Guid industryId)
    {
        _guard.RequireGovernmentUser();
        if (industryId == Guid.Empty) throw new ArgumentException("Industry Id is required.", nameof(industryId));

        var row = await _db.Industries.AsNoTracking().Where(x => !x.IsDeleted && x.Id == industryId)
            .Select(x => new IndustryRegistryDetailsDto
            {
                IndustryId = x.Id,
                CompanyName = x.CompanyName,
                RegistrationId = x.RegistrationId,
                GSTIN = x.GSTIN,
                SectorName = x.Sector.Name,
                State = x.Plants.Where(p => !p.IsDeleted && p.Location != null)
                    .OrderByDescending(p => p.IsPrimary)
                    .Select(p => p.Location!.State)
                    .FirstOrDefault() ?? "Unspecified",
                ContactPerson = x.Contacts.Where(c => !c.IsDeleted && c.IsPrimary).Select(c => c.FullName).FirstOrDefault() ?? "",
                Email = x.Email,
                PlantCount = x.Plants.Count(p => !p.IsDeleted),
                WasteListings = x.Plants.Where(p => !p.IsDeleted)
                    .SelectMany(p => _db.WasteInventories.Where(w => !w.IsDeleted && w.PlantId == p.Id))
                    .SelectMany(w => w.MarketplaceListings.Where(l => !l.IsDeleted)).Count(),
                CompletedExchanges = _db.Transactions.Count(t => !t.IsDeleted && t.Status == TransactionStatus.Completed &&
                    (t.SellerIndustryId == x.Id || t.BuyerIndustryId == x.Id)),
                WasteRecovered = (_db.Transactions.Where(t => !t.IsDeleted && t.Status == TransactionStatus.Completed &&
                    (t.SellerIndustryId == x.Id || t.BuyerIndustryId == x.Id)).Sum(t => (decimal?)t.Quantity) ?? 0m).ToString(),
                Status = x.Status,
                RegisteredOn = x.CreatedAt
            }).FirstOrDefaultAsync();

        if (row is null) return null;
        var reviewed = await _db.ComplianceSubmissions.AsNoTracking().CountAsync(x => !x.IsDeleted && x.IndustryId == industryId && x.Status != "Draft" && x.Status != "Submitted");
        var approved = await _db.ComplianceSubmissions.AsNoTracking().CountAsync(x => !x.IsDeleted && x.IndustryId == industryId && x.Status == "Approved");
        row.CompliancePercentage = reviewed == 0 ? 0 : Math.Round(approved * 100m / reviewed, 2);
        return row;
    }
}
