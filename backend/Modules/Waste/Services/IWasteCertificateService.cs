using backend.DTOs.WasteCertificates;

namespace backend.Services.Waste;

/// <summary>Defines industry-scoped waste certificate file operations.</summary>
public interface IWasteCertificateService
{
    Task<WasteCertificateDto> UploadForCurrentIndustryAsync(
        Guid inventoryId,
        UploadWasteCertificateDto request,
        CancellationToken cancellationToken = default);

    Task<StoredWasteCertificateDownloadDto> OpenVisibleAsync(
        Guid certificateId,
        CancellationToken cancellationToken = default);
}

public sealed class StoredWasteCertificateDownloadDto : IDisposable
{
    public Stream Content { get; set; } = Stream.Null;
    public string ContentType { get; set; } = "application/octet-stream";
    public string DownloadFileName { get; set; } = string.Empty;

    public void Dispose() => Content.Dispose();
}
