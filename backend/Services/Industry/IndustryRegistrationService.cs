using backend.Data;
using backend.DTOs.Industry;
using backend.Models.Registration;
using backend.Services.Registration;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace backend.Services.Industries;

/// <summary>
/// Implements the public pre-approval registration-application workflow.
/// </summary>
public class IndustryRegistrationService
    : IIndustryRegistrationService
{
    private readonly ApplicationDbContext _context;
    private readonly IRegistrationGovernmentNotificationService _notifications;
    private readonly ILogger<IndustryRegistrationService> _logger;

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
        ApplicationDbContext context,
        IRegistrationGovernmentNotificationService notifications,
        ILogger<IndustryRegistrationService> logger)
    {
        _context = context
            ?? throw new ArgumentNullException(
                nameof(context));
        _notifications = notifications
            ?? throw new ArgumentNullException(nameof(notifications));
        _logger = logger
            ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<IndustryRegistrationResponseDto> RegisterAsync(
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

        var openApplicationWithGstin = await _context.RegistrationApplications
            .AsNoTracking()
            .AnyAsync(application =>
                !application.IsDeleted &&
                application.Status != RegistrationApplicationStatuses.Approved &&
                application.Status != RegistrationApplicationStatuses.Rejected &&
                application.Status != RegistrationApplicationStatuses.Withdrawn &&
                application.GSTIN == gstin);
        if (openApplicationWithGstin)
        {
            throw new InvalidOperationException(
                "An open registration application already uses this GSTIN.");
        }

        var openApplicationWithCin = await _context.RegistrationApplications
            .AsNoTracking()
            .AnyAsync(application =>
                !application.IsDeleted &&
                application.Status != RegistrationApplicationStatuses.Approved &&
                application.Status != RegistrationApplicationStatuses.Rejected &&
                application.Status != RegistrationApplicationStatuses.Withdrawn &&
                application.CIN == cin);
        if (openApplicationWithCin)
        {
            throw new InvalidOperationException(
                "An open registration application already uses this CIN.");
        }

        var openApplicationWithPlantCode = await _context.RegistrationApplications
            .AsNoTracking()
            .AnyAsync(application =>
                !application.IsDeleted &&
                application.Status != RegistrationApplicationStatuses.Approved &&
                application.Status != RegistrationApplicationStatuses.Rejected &&
                application.Status != RegistrationApplicationStatuses.Withdrawn &&
                application.PrimaryPlantCode == plantCode);
        if (openApplicationWithPlantCode)
        {
            throw new InvalidOperationException(
                "An open registration application already uses this plant code.");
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

        var currentTime = DateTime.UtcNow;
        var trackingSecret = CreateTrackingSecret();
        var application = new RegistrationApplication
        {
            Id = Guid.NewGuid(),
            ApplicationReference = CreateApplicationReference(),
            TrackingSecretHash = HashTrackingSecret(trackingSecret),
            Status = RegistrationApplicationStatuses.Submitted,
            CompanyName = companyName,
            GSTIN = gstin,
            CIN = cin,
            Email = email,
            Phone = phone,
            Website = NormalizeOptional(request.Website),
            RegisteredAddress = request.RegisteredAddress.Trim(),
            FoundedYear = request.FoundedYear,
            EmployeeCount = request.EmployeeCount,
            SectorId = request.SectorId,
            PrimaryPlantName = request.PlantName.Trim(),
            PrimaryPlantCode = plantCode,
            PrimaryPlantType = request.PlantType.Trim(),
            PrimaryPlantAddress = request.PlantAddress.Trim(),
            PrimaryPlantAnnualCapacity = request.AnnualCapacity,
            PrimaryPlantEmployeeCount = request.PlantEmployeeCount,
            PrimaryPlantLatitude = request.Latitude,
            PrimaryPlantLongitude = request.Longitude,
            PrimaryContactName = request.ContactName.Trim(),
            PrimaryContactDesignation = request.Designation.Trim(),
            PrimaryContactEmail = contactEmail,
            PrimaryContactPhone = request.ContactPhone.Trim(),
            CreatedAt = currentTime,
            IsDeleted = false,
            StatusHistory =
            [
                new RegistrationApplicationStatusHistory
                {
                    Id = Guid.NewGuid(),
                    NewStatus = RegistrationApplicationStatuses.Submitted,
                    CreatedAt = currentTime
                }
            ]
        };

        try
        {
            await _context.RegistrationApplications
                .AddAsync(application);

            await _notifications.QueueApplicationSubmittedAsync(application);

            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Registration application {RegistrationApplicationId} was submitted.",
                application.Id);
        }
        catch (DbUpdateException exception)
        {
            throw new InvalidOperationException(
                "The registration application could not be saved. " +
                "Verify that the company, sector, plant, and " +
                "contact information are valid.",
                exception);
        }

        return new IndustryRegistrationResponseDto
        {
            Success = true,
            Status = application.Status,
            ApplicationReference = application.ApplicationReference,
            TrackingSecret = trackingSecret,
            Message = "Registration application submitted successfully. Store the tracking secret securely."
        };
    }

    /// <inheritdoc />
    public async Task<RegistrationTrackingResponseDto> TrackAsync(
        RegistrationTrackingRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var reference = request.ApplicationReference?.Trim();
        if (string.IsNullOrWhiteSpace(reference) ||
            string.IsNullOrWhiteSpace(request.TrackingSecret))
        {
            throw ApplicationNotFound();
        }

        var application = await _context.RegistrationApplications
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                !item.IsDeleted &&
                item.ApplicationReference == reference);

        var suppliedHash = HashTrackingSecret(request.TrackingSecret);
        var expectedHash = application?.TrackingSecretHash ?? new string('0', 64);
        if (application is null ||
            !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expectedHash),
                Encoding.UTF8.GetBytes(suppliedHash)))
        {
            throw ApplicationNotFound();
        }

        return new RegistrationTrackingResponseDto
        {
            ApplicationReference = application.ApplicationReference,
            Status = application.Status,
            SubmittedAt = application.CreatedAt
        };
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

    private static KeyNotFoundException ApplicationNotFound() =>
        new("The application could not be found.");

    private static string CreateApplicationReference() =>
        $"REG-{Guid.NewGuid():N}".ToUpperInvariant();

    private static string CreateTrackingSecret()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(randomBytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static string HashTrackingSecret(string trackingSecret) =>
        Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(trackingSecret)));
}
