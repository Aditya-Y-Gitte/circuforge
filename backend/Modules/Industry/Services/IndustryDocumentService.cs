using backend.Data;
using backend.DTOs.IndustryDocuments;
using backend.Models.Industries;
using backend.Services.Infrastructure;
using backend.Services.Storage;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Industries;

/// <summary>Provides secure document operations for the authenticated industry.</summary>
public class IndustryDocumentService : IIndustryDocumentService
{
    private readonly ApplicationDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public IndustryDocumentService(
        ApplicationDbContext db,
        IFileStorageService storage,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task<List<IndustryDocumentDto>> GetCurrentIndustryDocumentsAsync()
    {
        var industryId = IndustryId();
        var entities = await _db.IndustryDocuments.AsNoTracking()
            .Where(x => x.IndustryId == industryId && !x.IsDeleted)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
        return entities.Select(Map).ToList();
    }

    public async Task<IndustryDocumentDto> UploadForCurrentIndustryAsync(
        UploadIndustryDocumentDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        Require(dto.DocumentName, nameof(dto.DocumentName));
        Require(dto.DocumentType, nameof(dto.DocumentType));
        ArgumentNullException.ThrowIfNull(dto.File);
        var industryId = IndustryId();
        var stored = await _storage.UploadAsync(
            dto.File,
            "industry-documents",
            cancellationToken);
        var document = new IndustryDocument
        {
            Id = Guid.NewGuid(),
            IndustryId = industryId,
            DocumentName = dto.DocumentName.Trim(),
            DocumentType = dto.DocumentType.Trim(),
            FileUrl = stored.StorageKey,
            FileType = stored.ContentType,
            FileSize = stored.FileSize,
            ExpiryDate = dto.ExpiryDate,
            Status = "Valid",
            CreatedAt = _clock.UtcNow,
            CreatedByUserId = _currentUser.UserId,
            IsDeleted = false
        };
        try
        {
            await _db.IndustryDocuments.AddAsync(document, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
            return Map(document);
        }
        catch
        {
            await _storage.DeleteAsync(stored.StorageKey, cancellationToken);
            throw;
        }
    }

    public async Task<StoredIndustryDocumentDownloadDto>
        OpenCurrentIndustryDocumentAsync(
            Guid documentId,
            CancellationToken cancellationToken = default)
    {
        var document = await OwnedDocumentAsync(documentId, false, cancellationToken);
        var stored = await _storage.OpenReadAsync(document.FileUrl, cancellationToken);
        return new StoredIndustryDocumentDownloadDto
        {
            Content = stored.Content,
            ContentType = stored.ContentType,
            DownloadFileName = SanitizeDownloadName(
                document.DocumentName,
                Path.GetExtension(document.FileUrl))
        };
    }

    public async Task<bool> DeleteForCurrentIndustryAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var document = await OwnedDocumentAsync(documentId, true, cancellationToken);
        document.IsDeleted = true;
        document.UpdatedAt = _clock.UtcNow;
        document.UpdatedByUserId = _currentUser.UserId;
        await _db.SaveChangesAsync(cancellationToken);
        await _storage.DeleteAsync(document.FileUrl, cancellationToken);
        return true;
    }

    private async Task<IndustryDocument> OwnedDocumentAsync(
        Guid documentId,
        bool tracking,
        CancellationToken cancellationToken)
    {
        if (documentId == Guid.Empty)
            throw new ArgumentException("Document identifier is required.", nameof(documentId));
        var industryId = IndustryId();
        var query = tracking
            ? _db.IndustryDocuments
            : _db.IndustryDocuments.AsNoTracking();
        return await query.FirstOrDefaultAsync(x =>
            x.Id == documentId && x.IndustryId == industryId && !x.IsDeleted,
            cancellationToken)
            ?? throw new KeyNotFoundException(
                "Document was not found for the current industry.");
    }

    private Guid IndustryId() =>
        _currentUser.IsAuthenticated &&
        _currentUser.IndustryId is Guid id && id != Guid.Empty
            ? id
            : throw new UnauthorizedAccessException(
                "Current user is not associated with an industry.");

    private static void Require(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{name} is required.", name);
    }

    private static string SanitizeDownloadName(string name, string extension)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var safe = new string(name.Where(x => !invalid.Contains(x)).ToArray()).Trim();
        return $"{(string.IsNullOrWhiteSpace(safe) ? "document" : safe)}{extension}";
    }

    private static IndustryDocumentDto MapExpression(IndustryDocument x) => Map(x);
    private static IndustryDocumentDto Map(IndustryDocument x) => new()
    {
        Id = x.Id,
        IndustryId = x.IndustryId,
        DocumentName = x.DocumentName,
        DocumentType = x.DocumentType,
        FileUrl = $"/api/v1/industry/documents/{x.Id}/download",
        FileType = x.FileType,
        FileSize = x.FileSize,
        ExpiryDate = x.ExpiryDate,
        Status = x.ExpiryDate.HasValue && x.ExpiryDate < DateOnly.FromDateTime(DateTime.UtcNow)
            ? "Expired"
            : x.Status
    };
}
