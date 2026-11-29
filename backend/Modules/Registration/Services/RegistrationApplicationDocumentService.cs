using System.Security.Cryptography;
using System.Text;
using backend.Data;
using backend.DTOs.Industry;
using backend.Modules.Registration.Contracts;
using backend.Models.Registration;
using backend.Services.Infrastructure;
using backend.Services.Storage;
using Microsoft.EntityFrameworkCore;

namespace backend.Modules.Registration.Services;

/// <summary>
/// Provides storage and review operations for documents owned by an
/// application before an operational organization exists.
/// </summary>
public sealed class RegistrationApplicationDocumentService
    : IRegistrationApplicationDocumentService
{
    private const string StorageFolder = "registration-application-documents";
    private readonly ApplicationDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public RegistrationApplicationDocumentService(
        ApplicationDbContext db,
        IFileStorageService storage,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _storage = storage;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<RegistrationApplicationDocumentDto>>
        GetForApplicantAsync(
            RegistrationTrackingRequestDto credentials,
            CancellationToken cancellationToken = default)
    {
        var application = await AuthenticateApplicantAsync(credentials, cancellationToken);
        return await _db.RegistrationApplicationDocuments
            .AsNoTracking()
            .Where(document =>
                document.RegistrationApplicationId == application.Id &&
                !document.IsDeleted)
            .OrderByDescending(document => document.CreatedAt)
            .Select(document => Map(document))
            .ToListAsync(cancellationToken);
    }

    public async Task<RegistrationApplicationDocumentDto> UploadAsync(
        UploadRegistrationApplicationDocumentDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var application = await AuthenticateApplicantAsync(request, cancellationToken);
        EnsureDocumentSubmissionAllowed(application);
        return await StoreAsync(application, request, null, cancellationToken);
    }

    public async Task<RegistrationApplicationDocumentDto> ReplaceAsync(
        Guid documentId,
        UploadRegistrationApplicationDocumentDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var application = await AuthenticateApplicantAsync(request, cancellationToken);
        EnsureDocumentSubmissionAllowed(application);
        var replaced = await _db.RegistrationApplicationDocuments.SingleOrDefaultAsync(
            document =>
                document.Id == documentId &&
                document.RegistrationApplicationId == application.Id &&
                !document.IsDeleted,
            cancellationToken) ?? throw NotFound();

        if (replaced.Status != RegistrationApplicationDocumentStatuses.Rejected)
        {
            throw new InvalidOperationException(
                "Only rejected application documents can be replaced.");
        }

        return await StoreAsync(application, request, replaced, cancellationToken);
    }

    public async Task<StoredRegistrationApplicationDocumentDownload>
        OpenForApplicantAsync(
            Guid documentId,
            RegistrationTrackingRequestDto credentials,
            CancellationToken cancellationToken = default)
    {
        var application = await AuthenticateApplicantAsync(credentials, cancellationToken);
        var document = await FindDocumentAsync(
            application.Id,
            documentId,
            tracking: false,
            cancellationToken);
        return await OpenAsync(document, cancellationToken);
    }

    public async Task<IReadOnlyList<RegistrationApplicationDocumentDto>>
        GetForReviewAsync(
            Guid applicationId,
            CancellationToken cancellationToken = default)
    {
        await EnsureApplicationExistsAsync(applicationId, cancellationToken);
        return await _db.RegistrationApplicationDocuments
            .AsNoTracking()
            .Where(document =>
                document.RegistrationApplicationId == applicationId &&
                !document.IsDeleted)
            .OrderByDescending(document => document.CreatedAt)
            .Select(document => Map(document))
            .ToListAsync(cancellationToken);
    }

    public async Task<StoredRegistrationApplicationDocumentDownload>
        OpenForReviewAsync(
            Guid applicationId,
            Guid documentId,
            CancellationToken cancellationToken = default)
    {
        var document = await FindDocumentAsync(
            applicationId,
            documentId,
            tracking: false,
            cancellationToken);
        return await OpenAsync(document, cancellationToken);
    }

    public async Task<RegistrationApplicationDocumentDto> ReviewAsync(
        Guid applicationId,
        Guid documentId,
        ReviewRegistrationApplicationDocumentDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!RegistrationApplicationDocumentStatuses.IsReviewOutcome(request.Status))
        {
            throw new ArgumentException(
                "Document status must be ACCEPTED or REJECTED.",
                nameof(request.Status));
        }

        await EnsureDocumentReviewAllowedAsync(applicationId, cancellationToken);
        var document = await FindDocumentAsync(
            applicationId,
            documentId,
            tracking: true,
            cancellationToken);
        if (document.Status != RegistrationApplicationDocumentStatuses.PendingReview)
        {
            throw new InvalidOperationException(
                "Only pending application documents can be reviewed.");
        }

        var now = _clock.UtcNow;
        document.Status = request.Status;
        document.ApplicantVisibleRemarks = Optional(request.ApplicantVisibleRemarks);
        document.ReviewedByUserId = _currentUser.UserId;
        document.ReviewedAt = now;
        document.UpdatedAt = now;
        document.UpdatedByUserId = _currentUser.UserId;
        await _db.SaveChangesAsync(cancellationToken);
        return Map(document);
    }

    private async Task<RegistrationApplicationDocumentDto> StoreAsync(
        RegistrationApplication application,
        UploadRegistrationApplicationDocumentDto request,
        RegistrationApplicationDocument? replaced,
        CancellationToken cancellationToken)
    {
        var documentName = Required(request.DocumentName, nameof(request.DocumentName));
        var documentType = Required(request.DocumentType, nameof(request.DocumentType));
        ArgumentNullException.ThrowIfNull(request.File);

        var stored = await _storage.UploadAsync(
            request.File,
            StorageFolder,
            cancellationToken);
        var now = _clock.UtcNow;
        var document = new RegistrationApplicationDocument
        {
            Id = Guid.NewGuid(),
            RegistrationApplicationId = application.Id,
            DocumentName = documentName,
            DocumentType = documentType,
            StorageKey = stored.StorageKey,
            OriginalFileName = stored.OriginalFileName,
            ContentType = stored.ContentType,
            FileSize = stored.FileSize,
            Status = RegistrationApplicationDocumentStatuses.PendingReview,
            ReplacesDocumentId = replaced?.Id,
            CreatedAt = now,
            CreatedByUserId = null
        };

        if (replaced is not null)
        {
            replaced.Status = RegistrationApplicationDocumentStatuses.Replaced;
            replaced.UpdatedAt = now;
        }

        try
        {
            _db.RegistrationApplicationDocuments.Add(document);
            await _db.SaveChangesAsync(cancellationToken);
            return Map(document);
        }
        catch
        {
            await _storage.DeleteAsync(stored.StorageKey, CancellationToken.None);
            throw;
        }
    }

    private async Task<RegistrationApplication> AuthenticateApplicantAsync(
        RegistrationTrackingRequestDto credentials,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(credentials);
        return await AuthenticateApplicantAsync(
            credentials.ApplicationReference,
            credentials.TrackingSecret,
            cancellationToken);
    }

    private async Task<RegistrationApplication> AuthenticateApplicantAsync(
        UploadRegistrationApplicationDocumentDto credentials,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(credentials);
        return await AuthenticateApplicantAsync(
            credentials.ApplicationReference,
            credentials.TrackingSecret,
            cancellationToken);
    }

    private async Task<RegistrationApplication> AuthenticateApplicantAsync(
        string? applicationReference,
        string? trackingSecret,
        CancellationToken cancellationToken)
    {
        var reference = applicationReference?.Trim();
        if (string.IsNullOrWhiteSpace(reference) ||
            string.IsNullOrWhiteSpace(trackingSecret))
        {
            throw NotFound();
        }

        var application = await _db.RegistrationApplications
            .SingleOrDefaultAsync(item =>
                item.ApplicationReference == reference && !item.IsDeleted,
                cancellationToken);
        var expectedHash = application?.TrackingSecretHash ?? new string('0', 64);
        var suppliedHash = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(trackingSecret)));
        if (application is null || !CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expectedHash),
                Encoding.UTF8.GetBytes(suppliedHash)))
        {
            throw NotFound();
        }

        return application;
    }

    private async Task EnsureApplicationExistsAsync(
        Guid applicationId,
        CancellationToken cancellationToken)
    {
        if (applicationId == Guid.Empty || !await _db.RegistrationApplications
                .AsNoTracking()
                .AnyAsync(application =>
                    application.Id == applicationId && !application.IsDeleted,
                    cancellationToken))
        {
            throw NotFound();
        }
    }

    private static void EnsureDocumentSubmissionAllowed(
        RegistrationApplication application)
    {
        if (application.Status is RegistrationApplicationStatuses.Approved or
            RegistrationApplicationStatuses.Rejected or
            RegistrationApplicationStatuses.Withdrawn)
        {
            throw new InvalidOperationException(
                "Documents cannot be submitted for a completed registration application.");
        }
    }

    private async Task EnsureDocumentReviewAllowedAsync(
        Guid applicationId,
        CancellationToken cancellationToken)
    {
        var status = await _db.RegistrationApplications
            .AsNoTracking()
            .Where(application =>
                application.Id == applicationId && !application.IsDeleted)
            .Select(application => application.Status)
            .SingleOrDefaultAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(status))
        {
            throw NotFound();
        }

        if (status is RegistrationApplicationStatuses.Approved or
            RegistrationApplicationStatuses.Rejected or
            RegistrationApplicationStatuses.Withdrawn)
        {
            throw new InvalidOperationException(
                "Documents cannot be reviewed for a completed registration application.");
        }
    }

    private async Task<RegistrationApplicationDocument> FindDocumentAsync(
        Guid applicationId,
        Guid documentId,
        bool tracking,
        CancellationToken cancellationToken)
    {
        if (applicationId == Guid.Empty || documentId == Guid.Empty)
        {
            throw NotFound();
        }

        var query = tracking
            ? _db.RegistrationApplicationDocuments
            : _db.RegistrationApplicationDocuments.AsNoTracking();
        return await query.SingleOrDefaultAsync(document =>
            document.Id == documentId &&
            document.RegistrationApplicationId == applicationId &&
            !document.IsDeleted,
            cancellationToken) ?? throw NotFound();
    }

    private async Task<StoredRegistrationApplicationDocumentDownload> OpenAsync(
        RegistrationApplicationDocument document,
        CancellationToken cancellationToken)
    {
        var stored = await _storage.OpenReadAsync(document.StorageKey, cancellationToken);
        return new StoredRegistrationApplicationDocumentDownload
        {
            Content = stored.Content,
            ContentType = stored.ContentType,
            DownloadFileName = SanitizeDownloadName(document.OriginalFileName)
        };
    }

    private static RegistrationApplicationDocumentDto Map(
        RegistrationApplicationDocument document) => new()
    {
        Id = document.Id,
        DocumentName = document.DocumentName,
        DocumentType = document.DocumentType,
        OriginalFileName = document.OriginalFileName,
        ContentType = document.ContentType,
        FileSize = document.FileSize,
        Status = document.Status,
        ApplicantVisibleRemarks = document.ApplicantVisibleRemarks,
        ReplacesDocumentId = document.ReplacesDocumentId,
        SubmittedAt = document.CreatedAt,
        ReviewedAt = document.ReviewedAt
    };

    private static string Required(string? value, string name) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException($"{name} is required.", name)
            : value.Trim();

    private static string? Optional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string SanitizeDownloadName(string name)
    {
        var safe = new string(name.Where(character =>
            !Path.GetInvalidFileNameChars().Contains(character)).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(safe) ? "document" : safe;
    }

    private static KeyNotFoundException NotFound() =>
        new("Registration application document was not found.");
}
