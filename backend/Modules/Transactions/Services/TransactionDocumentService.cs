using backend.Data;
using backend.DTOs.TransactionDocuments;
using backend.Models.Transactions;
using backend.Services.Infrastructure;
using backend.Services.Storage;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Transactions;

/// <summary>Provides transaction-document operations for either transaction party.</summary>
public sealed class TransactionDocumentService : ITransactionDocumentService
{
    private readonly ApplicationDbContext _db;
    private readonly IFileStorageService _storage;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public TransactionDocumentService(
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

    public async Task<TransactionDocumentDto> UploadAsync(
        Guid transactionId,
        UploadTransactionDocumentDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateRequest(transactionId, request);
        var industryId = CurrentIndustryId();

        var isParty = await _db.Transactions.AsNoTracking().AnyAsync(transaction =>
            transaction.Id == transactionId &&
            !transaction.IsDeleted &&
            (transaction.SellerIndustryId == industryId ||
             transaction.BuyerIndustryId == industryId),
            cancellationToken);
        if (!isParty)
            throw new KeyNotFoundException(
                "Transaction was not found for the current industry.");

        var stored = await _storage.UploadAsync(
            request.File,
            "transaction-documents",
            cancellationToken);
        var now = _clock.UtcNow;
        var document = new TransactionDocument
        {
            Id = Guid.NewGuid(),
            TransactionId = transactionId,
            DocumentNumber = CreateDocumentNumber(now),
            DocumentName = request.DocumentName.Trim(),
            DocumentType = request.DocumentType.Trim(),
            FileUrl = stored.StorageKey,
            FileType = stored.ContentType,
            FileSize = stored.FileSize,
            IssueDate = request.IssueDate,
            ExpiryDate = request.ExpiryDate,
            Status = request.ExpiryDate is DateOnly expiry &&
                     expiry < DateOnly.FromDateTime(now)
                ? "Expired"
                : "Uploaded",
            Remarks = Optional(request.Remarks),
            CreatedAt = now,
            CreatedByUserId = _currentUser.UserId,
            IsDeleted = false
        };

        try
        {
            await _db.TransactionDocuments.AddAsync(document, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await _storage.DeleteAsync(stored.StorageKey);
            throw;
        }

        return Map(document);
    }

    public async Task<StoredTransactionDocumentDownloadDto> OpenAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        if (documentId == Guid.Empty)
            throw new ArgumentException(
                "Document identifier is required.",
                nameof(documentId));
        var industryId = CurrentIndustryId();
        var document = await _db.TransactionDocuments.AsNoTracking()
            .Where(item =>
                item.Id == documentId &&
                !item.IsDeleted &&
                !item.Transaction.IsDeleted &&
                (item.Transaction.SellerIndustryId == industryId ||
                 item.Transaction.BuyerIndustryId == industryId))
            .Select(item => new
            {
                item.DocumentName,
                item.FileUrl
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException(
                "Document was not found for the current industry.");

        var file = await _storage.OpenReadAsync(
            document.FileUrl,
            cancellationToken);
        return new StoredTransactionDocumentDownloadDto
        {
            Content = file.Content,
            ContentType = file.ContentType,
            DownloadFileName = SanitizeDownloadName(
                document.DocumentName,
                Path.GetExtension(document.FileUrl))
        };
    }

    private Guid CurrentIndustryId() =>
        _currentUser.IsAuthenticated &&
        _currentUser.IndustryId is Guid id &&
        id != Guid.Empty
            ? id
            : throw new UnauthorizedAccessException(
                "Current user is not associated with an industry.");

    private static void ValidateRequest(
        Guid transactionId,
        UploadTransactionDocumentDto request)
    {
        if (transactionId == Guid.Empty)
            throw new ArgumentException(
                "Transaction identifier is required.",
                nameof(transactionId));
        Require(request.DocumentName, nameof(request.DocumentName));
        Require(request.DocumentType, nameof(request.DocumentType));
        ArgumentNullException.ThrowIfNull(request.File);
        if (request.IssueDate.HasValue &&
            request.ExpiryDate.HasValue &&
            request.ExpiryDate.Value < request.IssueDate.Value)
        {
            throw new ArgumentException(
                "Document expiry date cannot be earlier than its issue date.",
                nameof(request.ExpiryDate));
        }
    }

    private string CreateDocumentNumber(DateTime now) =>
        $"DOC-{now:yyyyMMddHHmmssfff}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

    private static string? Optional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void Require(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{name} is required.", name);
    }

    private static string SanitizeDownloadName(string name, string extension)
    {
        var safe = new string(name
            .Where(character =>
                !Path.GetInvalidFileNameChars().Contains(character) &&
                character is not '/' and not '\\')
            .ToArray())
            .Trim();
        return $"{(string.IsNullOrWhiteSpace(safe) ? "document" : safe)}{extension}";
    }

    private static TransactionDocumentDto Map(TransactionDocument document) => new()
    {
        Id = document.Id,
        DocumentNumber = document.DocumentNumber,
        DocumentName = document.DocumentName,
        DocumentType = document.DocumentType,
        FileUrl = $"/api/v1/transactions/documents/{document.Id}/download",
        FileType = document.FileType,
        FileSize = document.FileSize,
        IssueDate = document.IssueDate,
        ExpiryDate = document.ExpiryDate,
        Status = document.Status,
        Remarks = document.Remarks
    };
}
