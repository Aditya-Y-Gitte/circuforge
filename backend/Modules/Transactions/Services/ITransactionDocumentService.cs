using backend.DTOs.TransactionDocuments;

namespace backend.Services.Transactions;

/// <summary>Defines transaction-document operations for either transaction party.</summary>
public interface ITransactionDocumentService
{
    Task<TransactionDocumentDto> UploadAsync(
        Guid transactionId,
        UploadTransactionDocumentDto request,
        CancellationToken cancellationToken = default);

    Task<StoredTransactionDocumentDownloadDto> OpenAsync(
        Guid documentId,
        CancellationToken cancellationToken = default);
}

public sealed class StoredTransactionDocumentDownloadDto : IDisposable
{
    public Stream Content { get; set; } = Stream.Null;
    public string ContentType { get; set; } = "application/octet-stream";
    public string DownloadFileName { get; set; } = string.Empty;

    public void Dispose() => Content.Dispose();
}
