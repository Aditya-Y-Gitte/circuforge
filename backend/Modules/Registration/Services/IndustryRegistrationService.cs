using backend.Data;
using backend.DTOs.Industry;
using backend.DTOs.Masters.Sectors;
using backend.Models.Identity;
using backend.Modules.Identity;
using backend.Modules.Registration.Contracts;
using backend.Models.Registration;
using backend.Modules.Registration;
using backend.Services.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace backend.Modules.Registration.Services;

/// <summary>
/// Implements the public pre-approval registration-application workflow.
/// </summary>
public class IndustryRegistrationService
    : IIndustryRegistrationService
{
    private static readonly Regex GstinPattern = new(
        "^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][A-Z0-9]{3}$",
        RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    private static readonly Regex CinPattern = new(
        "^[LU][0-9]{5}[A-Z]{2}[0-9]{4}[A-Z]{3}[0-9]{6}$",
        RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    private static readonly Regex PhonePattern = new(
        "^\\+?[1-9][0-9]{7,14}$",
        RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    private static readonly Regex PlantCodePattern = new(
        "^[A-Z0-9][A-Z0-9_-]{0,99}$",
        RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    private static readonly EmailAddressAttribute EmailValidator = new();

    private readonly ApplicationDbContext _context;
    private readonly IRegistrationGovernmentNotificationService _notifications;
    private readonly ILogger<IndustryRegistrationService> _logger;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IPasswordPolicyService _passwordPolicy;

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
        ILogger<IndustryRegistrationService> logger,
        IPasswordHasher<User> passwordHasher,
        IPasswordPolicyService passwordPolicy)
    {
        _context = context
            ?? throw new ArgumentNullException(
                nameof(context));
        _notifications = notifications
            ?? throw new ArgumentNullException(nameof(notifications));
        _logger = logger
            ?? throw new ArgumentNullException(nameof(logger));
        _passwordHasher = passwordHasher
            ?? throw new ArgumentNullException(nameof(passwordHasher));
        _passwordPolicy = passwordPolicy
            ?? throw new ArgumentNullException(nameof(passwordPolicy));
    }

    public async Task<IReadOnlyList<SectorDto>> GetAvailableSectorsAsync(
        CancellationToken cancellationToken = default)
    {
        var sectors = await _context.Sectors
            .AsNoTracking()
            .Where(sector => !sector.IsDeleted)
            .OrderBy(sector => sector.Name)
            .Select(sector => new SectorDto
            {
                Id = sector.Id,
                Name = sector.Name,
                Description = sector.Description
            })
            .ToListAsync(cancellationToken);
        return sectors
            .Where(sector =>
                PhaseOneRegistrationSectors.IsSupported(sector.Name))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IndustryRegistrationResponseDto> RegisterAsync(
        RegisterIndustryRequestDTO request)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateRequest(request);
        _passwordPolicy.Validate(request.Password);

        var companyName =
            request.CompanyName.Trim();

        var gstin =
            request.GSTIN.Trim().ToUpperInvariant();

        var cin =
            request.CIN.Trim().ToUpperInvariant();

        var email =
            request.Email.Trim().ToLowerInvariant();

        var phone = NormalizePhone(request.Phone);

        var plantCode =
            request.PlantCode.Trim().ToUpperInvariant();

        var contactEmail =
            request.ContactEmail
                .Trim()
                .ToLowerInvariant();

        var contactPhone = NormalizePhone(request.ContactPhone);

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

        var contactEmailExists = await _context.Users
            .AsNoTracking()
            .AnyAsync(user => user.Email.ToLower() == contactEmail);
        if (contactEmailExists)
        {
            throw new InvalidOperationException(
                "The primary contact email is already associated with an account.");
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
            ApplicantPasswordHash = _passwordHasher.HashPassword(
                new User
                {
                    Id = Guid.NewGuid(),
                    Email = contactEmail
                },
                request.Password),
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
            PrimaryContactPhone = contactPhone,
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
            Message = "Registration application submitted successfully. Store the tracking secret securely. " +
                "After approval, sign in with the primary contact email and password you set."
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
            AccountReady = application.Status == RegistrationApplicationStatuses.Approved &&
                application.ApprovedIndustryId.HasValue &&
                await _context.Users.AnyAsync(user =>
                    user.IndustryId == application.ApprovedIndustryId.Value &&
                    user.Email.ToLower() == application.PrimaryContactEmail.ToLower() &&
                    user.IsActive &&
                    !user.IsDeleted &&
                    user.UserRoles.Any(assignment =>
                        !assignment.IsDeleted &&
                        !assignment.Role.IsDeleted &&
                        assignment.Role.Name == AuthRoles.IndustryAdmin)),
            SubmittedAt = application.CreatedAt,
            InformationRequests = await _context.RegistrationInformationRequests
                .AsNoTracking()
                .Where(item =>
                    item.RegistrationApplicationId == application.Id &&
                    !item.IsDeleted)
                .OrderBy(item => item.CreatedAt)
                .Select(item => new RegistrationInformationRequestDto
                {
                    Id = item.Id,
                    RequestDetails = item.RequestDetails,
                    Status = item.Status,
                    ApplicantResponse = item.ApplicantResponse,
                    RequestedAt = item.CreatedAt,
                    RespondedAt = item.RespondedAt
                })
                .ToListAsync(),
            StatusHistory = await _context.RegistrationApplicationStatusHistory
                .AsNoTracking()
                .Where(item =>
                    item.RegistrationApplicationId == application.Id &&
                    !item.IsDeleted)
                .OrderBy(item => item.CreatedAt)
                .Select(item => new RegistrationApplicationHistoryItemDto
                {
                    Id = item.Id,
                    PreviousStatus = item.PreviousStatus,
                    NewStatus = item.NewStatus,
                    ApplicantVisibleRemarks = item.ApplicantVisibleRemarks,
                    ChangedAt = item.CreatedAt
                })
                .ToListAsync()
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
        ValidateTextLength(request.CompanyName, nameof(request.CompanyName), 200);

        RequireText(
            request.GSTIN,
            nameof(request.GSTIN));

        var gstin = request.GSTIN.Trim().ToUpperInvariant();
        if (!GstinPattern.IsMatch(gstin) || gstin.StartsWith("00", StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "GSTIN must contain a valid 15-character state, PAN, entity, and checksum structure.",
                nameof(request.GSTIN));
        }

        RequireText(
            request.CIN,
            nameof(request.CIN));

        var cin = request.CIN.Trim().ToUpperInvariant();
        if (!CinPattern.IsMatch(cin))
        {
            throw new ArgumentException(
                "CIN must use the 21-character company identification format.",
                nameof(request.CIN));
        }

        ValidateEmail(request.Email, nameof(request.Email));

        ValidatePhone(request.Phone, nameof(request.Phone));

        ValidateTextLength(
            request.RegisteredAddress,
            nameof(request.RegisteredAddress),
            1000);

        ValidateOptionalHttpUrl(request.Website, nameof(request.Website));
        ValidateOptionalHttpUrl(request.LogoUrl, nameof(request.LogoUrl));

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

        ValidateTextLength(request.PlantName, nameof(request.PlantName), 200);

        RequireText(
            request.PlantCode,
            nameof(request.PlantCode));

        if (!PlantCodePattern.IsMatch(request.PlantCode.Trim().ToUpperInvariant()))
        {
            throw new ArgumentException(
                "PlantCode may contain only letters, numbers, hyphens, and underscores.",
                nameof(request.PlantCode));
        }

        ValidateTextLength(request.PlantType, nameof(request.PlantType), 100);

        ValidateTextLength(request.PlantAddress, nameof(request.PlantAddress), 1000);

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

        ValidateTextLength(request.ContactName, nameof(request.ContactName), 200);

        ValidateEmail(request.ContactEmail, nameof(request.ContactEmail));

        ValidatePhone(request.ContactPhone, nameof(request.ContactPhone));

        ValidateTextLength(request.Designation, nameof(request.Designation), 150);

        if (!string.Equals(
                request.Password,
                request.ConfirmPassword,
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Password and confirmation do not match.",
                nameof(request.ConfirmPassword));
        }

        RequireText(request.Password, nameof(request.Password));
    }

    private static void ValidateTextLength(
        string? value,
        string propertyName,
        int maximumLength)
    {
        RequireText(value, propertyName);
        if (value!.Trim().Length > maximumLength)
        {
            throw new ArgumentException(
                $"{propertyName} cannot exceed {maximumLength} characters.",
                propertyName);
        }
    }

    private static void ValidateEmail(string? value, string propertyName)
    {
        RequireText(value, propertyName);
        var email = value!.Trim();
        if (email.Length > 320 || !EmailValidator.IsValid(email))
        {
            throw new ArgumentException(
                $"{propertyName} must be a valid email address.",
                propertyName);
        }
    }

    private static void ValidatePhone(string? value, string propertyName)
    {
        RequireText(value, propertyName);
        if (!PhonePattern.IsMatch(NormalizePhone(value!)))
        {
            throw new ArgumentException(
                $"{propertyName} must contain 8 to 15 digits and may start with +.",
                propertyName);
        }
    }

    private static void ValidateOptionalHttpUrl(string? value, string propertyName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        var url = value.Trim();
        if (url.Length > 2048 ||
            !Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException(
                $"{propertyName} must be an absolute HTTP or HTTPS URL.",
                propertyName);
        }
    }

    private static string NormalizePhone(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var character in value.Trim())
        {
            if (character is not (' ' or '-' or '(' or ')'))
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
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
