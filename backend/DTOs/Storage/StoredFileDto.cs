namespace backend.DTOs.Storage;

/// <summary>Represents trusted metadata for a file stored by the backend.</summary>
public class StoredFileDto
{
    public string StorageKey { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public long FileSize { get; set; }
}

/// <summary>Represents a file stream returned from storage.</summary>
public sealed class StoredFileDownloadDto : IDisposable
{
    public Stream Content { get; set; } = Stream.Null;
    public string ContentType { get; set; } = "application/octet-stream";
    public string DownloadFileName { get; set; } = string.Empty;
    public void Dispose() => Content.Dispose();
}
