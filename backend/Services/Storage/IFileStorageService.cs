using backend.DTOs.Storage;
using Microsoft.AspNetCore.Http;

namespace backend.Services.Storage;

/// <summary>Defines secure application file-storage operations.</summary>
public interface IFileStorageService
{
    Task<StoredFileDto> UploadAsync(
        IFormFile file,
        string folder,
        CancellationToken cancellationToken = default);

    Task<StoredFileDownloadDto> OpenReadAsync(
        string storageKey,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string storageKey,
        CancellationToken cancellationToken = default);
}
