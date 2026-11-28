
using backend.Data;
using backend.DTOs.Government.IndustryRegistry;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Government;
/// <summary>
/// Provides industry registry information and analytics
/// for government users.
/// </summary>
public interface IIndustryRegistryService
{
    /// <summary>
    /// Retrieves industries based on applied filters.
    /// </summary>
    Task<IndustryRegistryResponseDto> GetIndustriesAsync(
        IndustryRegistryFilterDto filter);

    /// <summary>
    /// Retrieves detailed information for a specific industry.
    /// </summary>
    Task<IndustryRegistryDetailsDto?> GetIndustryDetailsAsync(
        Guid industryId);
}

/// <summary>
/// Implementation of industry registry services.
/// </summary>
public class IndustryRegistryService
    : IIndustryRegistryService
{
    private readonly ApplicationDbContext _context;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="IndustryRegistryService"/>.
    /// </summary>
    public IndustryRegistryService(
        ApplicationDbContext context)
    {
        _context = context
            ?? throw new ArgumentNullException(nameof(context));
    }

    /// <summary>
    /// Returns industry registry information.
    /// </summary>
    public async Task<IndustryRegistryResponseDto>
        GetIndustriesAsync(
            IndustryRegistryFilterDto filter)
    {
        try
        {
            filter ??= new IndustryRegistryFilterDto();

            var response =
                new IndustryRegistryResponseDto();

            var industriesQuery =
                _context.Industries
                    .AsNoTracking()
                    .AsQueryable();

            // Search Filter
            if (!string.IsNullOrWhiteSpace(filter.SearchText))
            {
                industriesQuery = industriesQuery.Where(x =>
                    x.CompanyName.Contains(filter.SearchText));
            }

            // Status Filter
            if (!string.IsNullOrWhiteSpace(filter.Status))
            {
                industriesQuery = industriesQuery.Where(x =>
                    x.Status == filter.Status);
            }

            // KPI Metrics

            response.Metrics =
                new IndustryRegistryMetricsDto
                {
                    RegisteredIndustries =
                        await _context.Industries.CountAsync(),

                    RegisteredPlants =
                        await _context.Plants.CountAsync(),

                    ActiveIndustries =
                        await _context.Industries.CountAsync(),

                    IndustriesUnderReview = 0
                };

            // Industry Grid

            response.Industries =
                await industriesQuery
                    .Select(x => new IndustryRegistryDto
                    {
                        IndustryId = x.Id,
                        CompanyName = x.CompanyName,
                        RegistrationId = x.RegistrationId,
                        Status = x.Status,

                        PlantCount = 0,
                        WasteListingCount = 0,
                        CompliancePercentage = 0
                    })
                    .ToListAsync();

            return response;
        }
        catch (Exception ex)
        {
            throw new ApplicationException(
                "Failed to retrieve industry registry data.",
                ex);
        }
    }

    /// <summary>
    /// Retrieves detailed information for an industry.
    /// </summary>
    public async Task<IndustryRegistryDetailsDto?>
        GetIndustryDetailsAsync(
            Guid industryId)
    {
        if (industryId == Guid.Empty)
        {
            throw new ArgumentException(
                "Industry Id is required.",
                nameof(industryId));
        }

        try
        {
            var industry =
                await _context.Industries
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.Id == industryId);

            if (industry == null)
            {
                return null;
            }

            return new IndustryRegistryDetailsDto
            {
                IndustryId = industry.Id,
                CompanyName = industry.CompanyName,
                RegistrationId = industry.RegistrationId,
                Status = industry.Status,

                PlantCount = 0,
                WasteListings = 0,
                CompletedExchanges = 0,
                CompliancePercentage = 0,
                WasteRecovered = "0",

                // Replace with actual audit field if available
                RegisteredOn = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            throw new ApplicationException(
                "Failed to retrieve industry details.",
                ex);
        }
    }
}