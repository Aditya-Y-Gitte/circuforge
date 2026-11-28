using backend.Data;
using backend.DTOs.Industry;
using backend.Models.Industries;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Industries;

/// <summary>
/// Implements the temporary industry-registration workflow.
///
/// The service creates an industry, its primary plant, and its
/// primary contact person in a single database transaction.
///
/// Registration records are created with a pending-approval status.
/// This implementation should eventually be replaced by a dedicated
/// registration-application and approval workflow.
/// </summary>
public class IndustryRegistrationService
    : IIndustryRegistrationService
{
    private readonly ApplicationDbContext _context;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="IndustryRegistrationService"/> class.
    /// </summary>
    /// <param name="context">
    /// Database context used to access Circuforge data.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the database context is null.
    /// </exception>
    public IndustryRegistrationService(
        ApplicationDbContext context)
    {
        _context = context
            ?? throw new ArgumentNullException(
                nameof(context));
    }

    /// <inheritdoc />
    public async Task RegisterAsync(
        RegisterIndustryRequestDTO request)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateRequest(request);

        var companyName =
            request.CompanyName.Trim();

        var gstin =
            request.GSTIN.Trim().ToUpperInvariant();

        var cin =
            request.CIN.Trim().ToUpperInvariant();

        var email =
            request.Email.Trim().ToLowerInvariant();

        var phone =
            request.Phone.Trim();

        var plantCode =
            request.PlantCode.Trim().ToUpperInvariant();

        var contactEmail =
            request.ContactEmail
                .Trim()
                .ToLowerInvariant();

        var sector = await _context.Sectors
            .AsNoTracking()
            .Where(x =>
                x.Id == request.SectorId &&
                !x.IsDeleted)
            .Select(x => new { x.Name })
            .SingleOrDefaultAsync();

        if (sector is null ||
            !PhaseOneRegistrationSectors.IsSupported(sector.Name))
        {
            throw new ArgumentException(
                "Phase 1 registration is available only for Paper and Sugar sectors.",
                nameof(request.SectorId));
        }

        var gstinExists = await _context.Industries
            .AsNoTracking()
            .AnyAsync(x =>
                !x.IsDeleted &&
                x.GSTIN == gstin);

        if (gstinExists)
        {
            throw new InvalidOperationException(
                "An active industry already exists with this GSTIN.");
        }

        var cinExists = await _context.Industries
            .AsNoTracking()
            .AnyAsync(x =>
                !x.IsDeleted &&
                x.CIN == cin);

        if (cinExists)
        {
            throw new InvalidOperationException(
                "An active industry already exists with this CIN.");
        }

        var companyEmailExists = await _context.Industries
            .AsNoTracking()
            .AnyAsync(x =>
                !x.IsDeleted &&
                x.Email.ToLower() == email);

        if (companyEmailExists)
        {
            throw new InvalidOperationException(
                "An active industry already exists with this email address.");
        }

        var plantCodeExists = await _context.Plants
            .AsNoTracking()
            .AnyAsync(x =>
                !x.IsDeleted &&
                x.PlantCode == plantCode);

        if (plantCodeExists)
        {
            throw new InvalidOperationException(
                "An active plant already exists with this plant code.");
        }

        var industryId = Guid.NewGuid();
        var plantId = Guid.NewGuid();
        var currentTime = DateTime.UtcNow;

        var industry =
            new backend.Models.Industries.Industry
            {
                Id = industryId,
                CompanyName = companyName,
                RegistrationId =
                    CreateRegistrationId(industryId),
                GSTIN = gstin,
                CIN = cin,
                Email = email,
                Phone = phone,
                Website =
                    NormalizeOptional(request.Website),
                RegisteredAddress =
                    request.RegisteredAddress.Trim(),
                FoundedYear = request.FoundedYear,
                EmployeeCount = request.EmployeeCount,
                Status = "PendingApproval",
                SectorId = request.SectorId,
                LogoUrl =
                    NormalizeOptional(request.LogoUrl),
                CreatedAt = currentTime,
                UpdatedAt = null,
                IsDeleted = false
            };

        var plant = new Plant
        {
            Id = plantId,
            IndustryId = industryId,
            Name = request.PlantName.Trim(),
            PlantCode = plantCode,
            PlantType = request.PlantType.Trim(),
            Address = request.PlantAddress.Trim(),
            AnnualCapacity = request.AnnualCapacity,
            EmployeeCount =
                request.PlantEmployeeCount,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            IsPrimary = true,
            Status = "Active",
            CreatedAt = currentTime,
            UpdatedAt = null,
            IsDeleted = false
        };

        var contact = new ContactPerson
        {
            Id = Guid.NewGuid(),
            IndustryId = industryId,
            PlantId = plantId,
            FullName = request.ContactName.Trim(),
            Designation =
                request.Designation.Trim(),
            Email = contactEmail,
            Phone = request.ContactPhone.Trim(),
            IsPrimary = true,
            CreatedAt = currentTime,
            UpdatedAt = null,
            IsDeleted = false
        };

        await using var transaction =
            await _context.Database
                .BeginTransactionAsync();

        try
        {
            await _context.Industries
                .AddAsync(industry);

            await _context.Plants
                .AddAsync(plant);

            await _context.ContactPersons
                .AddAsync(contact);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
        }
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync();

            throw new InvalidOperationException(
                "The industry registration could not be saved. " +
                "Verify that the company, sector, plant, and " +
                "contact information are valid.",
                exception);
        }
    }

    /// <summary>
    /// Validates company, plant, and contact information contained
    /// in an industry-registration request.
    /// </summary>
    /// <param name="request">
    /// Registration request to validate.
    /// </param>
    private static void ValidateRequest(
        RegisterIndustryRequestDTO request)
    {
        RequireText(
            request.CompanyName,
            nameof(request.CompanyName));

        RequireText(
            request.GSTIN,
            nameof(request.GSTIN));

        RequireText(
            request.CIN,
            nameof(request.CIN));

        RequireText(
            request.Email,
            nameof(request.Email));

        RequireText(
            request.Phone,
            nameof(request.Phone));

        RequireText(
            request.RegisteredAddress,
            nameof(request.RegisteredAddress));

        ValidateIdentifier(
            request.SectorId,
            "Sector");

        ValidateFoundedYear(
            request.FoundedYear);

        if (request.EmployeeCount < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.EmployeeCount),
                "Company employee count cannot be negative.");
        }

        RequireText(
            request.PlantName,
            nameof(request.PlantName));

        RequireText(
            request.PlantCode,
            nameof(request.PlantCode));

        RequireText(
            request.PlantType,
            nameof(request.PlantType));

        RequireText(
            request.PlantAddress,
            nameof(request.PlantAddress));

        if (request.AnnualCapacity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.AnnualCapacity),
                "Annual plant capacity must be greater than zero.");
        }

        if (request.PlantEmployeeCount < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request.PlantEmployeeCount),
                "Plant employee count cannot be negative.");
        }

        ValidateCoordinates(
            request.Latitude,
            request.Longitude);

        RequireText(
            request.ContactName,
            nameof(request.ContactName));

        RequireText(
            request.ContactEmail,
            nameof(request.ContactEmail));

        RequireText(
            request.ContactPhone,
            nameof(request.ContactPhone));

        RequireText(
            request.Designation,
            nameof(request.Designation));
    }

    /// <summary>
    /// Validates the year in which the company was founded.
    /// </summary>
    /// <param name="foundedYear">
    /// Company founding year.
    /// </param>
    private static void ValidateFoundedYear(
        int foundedYear)
    {
        var currentYear =
            DateTime.UtcNow.Year;

        if (foundedYear < 1800 ||
            foundedYear > currentYear)
        {
            throw new ArgumentOutOfRangeException(
                nameof(foundedYear),
                $"Founded year must be between 1800 and {currentYear}.");
        }
    }

    /// <summary>
    /// Validates optional plant geographical coordinates.
    /// </summary>
    /// <param name="latitude">
    /// Optional plant latitude.
    /// </param>
    /// <param name="longitude">
    /// Optional plant longitude.
    /// </param>
    private static void ValidateCoordinates(
        decimal? latitude,
        decimal? longitude)
    {
        if (latitude.HasValue &&
            (latitude.Value < -90 ||
             latitude.Value > 90))
        {
            throw new ArgumentOutOfRangeException(
                nameof(latitude),
                "Latitude must be between -90 and 90.");
        }

        if (longitude.HasValue &&
            (longitude.Value < -180 ||
             longitude.Value > 180))
        {
            throw new ArgumentOutOfRangeException(
                nameof(longitude),
                "Longitude must be between -180 and 180.");
        }
    }

    /// <summary>
    /// Validates a required entity identifier.
    /// </summary>
    /// <param name="id">
    /// Identifier to validate.
    /// </param>
    /// <param name="entityName">
    /// Human-readable entity name used in validation messages.
    /// </param>
    private static void ValidateIdentifier(
        Guid id,
        string entityName)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(
                $"{entityName} identifier cannot be empty.",
                nameof(id));
        }
    }

    /// <summary>
    /// Validates that a required string contains a value.
    /// </summary>
    /// <param name="value">
    /// String value to validate.
    /// </param>
    /// <param name="propertyName">
    /// Property name used in the validation message.
    /// </param>
    private static void RequireText(
        string? value,
        string propertyName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                $"{propertyName} is required.",
                propertyName);
        }
    }

    /// <summary>
    /// Trims an optional string and converts a blank value to null.
    /// </summary>
    /// <param name="value">
    /// Optional string value.
    /// </param>
    /// <returns>
    /// A trimmed string or null when the supplied value is blank.
    /// </returns>
    private static string? NormalizeOptional(
        string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    /// <summary>
    /// Generates a unique registration identifier for an industry.
    /// </summary>
    /// <param name="industryId">
    /// Generated industry identifier.
    /// </param>
    /// <returns>
    /// A registration identifier containing the UTC timestamp
    /// and a portion of the industry identifier.
    /// </returns>
    private static string CreateRegistrationId(
        Guid industryId)
    {
        return
            $"IND-{DateTime.UtcNow:yyyyMMddHHmmssfff}-" +
            $"{industryId.ToString("N")[..6].ToUpperInvariant()}";
    }
}
