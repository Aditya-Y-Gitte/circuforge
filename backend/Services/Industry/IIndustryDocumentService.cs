using backend.DTOs.IndustryDocuments;

namespace backend.Services.Industries;

/// <summary>Defines document operations scoped to the authenticated industry.</summary>
public interface IIndustryDocumentService
{
    Task<List<IndustryDocumentDto>> GetCurrentIndustryDocumentsAsync();
    Task<IndustryDocumentDto> UploadForCurrentIndustryAsync(
        UploadIndustryDocumentDto dto,
        CancellationToken cancellationToken = default);
    Task<StoredIndustryDocumentDownloadDto> OpenCurrentIndustryDocumentAsync(
        Guid documentId,
        CancellationToken cancellationToken = default);
    Task<bool> DeleteForCurrentIndustryAsync(
        Guid documentId,
        CancellationToken cancellationToken = default);
}

public sealed class StoredIndustryDocumentDownloadDto : IDisposable
{
    public Stream Content { get; set; } = Stream.Null;
    public string ContentType { get; set; } = "application/octet-stream";
    public string DownloadFileName { get; set; } = string.Empty;
    public void Dispose() => Content.Dispose();
}
