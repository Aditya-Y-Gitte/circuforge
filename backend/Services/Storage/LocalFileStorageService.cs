using backend.DTOs.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace backend.Services.Storage;

/// <summary>
/// Stores validated uploads outside the public web root. Production deployments
/// must point this provider at the same durable mounted volume on every instance.
/// </summary>
public class LocalFileStorageService : IFileStorageService
{
    private static readonly HashSet<string> AllowedFolders =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "industry-documents", "waste-certificates",
            "compliance-certificates", "compliance-submissions",
            "corrective-actions", "transaction-documents",
            "company-logos", "registration-application-documents"
        };

    private static readonly Dictionary<string, string[]> AllowedMimeTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = new[] { "application/pdf" },
            [".jpg"] = new[] { "image/jpeg" },
            [".jpeg"] = new[] { "image/jpeg" },
            [".png"] = new[] { "image/png" }
        };

    private readonly string _rootPath;
    private readonly FileStorageOptions _options;

    public LocalFileStorageService(
        IWebHostEnvironment environment,
        IOptions<FileStorageOptions> options)
    {
        ArgumentNullException.ThrowIfNull(environment);
        _options = options?.Value
            ?? throw new ArgumentNullException(nameof(options));
        if (_options.MaximumFileSizeBytes <= 0 ||
            _options.AllowedExtensions is not { Length: > 0 })
        {
            throw new InvalidOperationException(
                "File storage size and allowed extensions must be configured.");
        }

        _rootPath = _options.ResolveRootPath(environment.ContentRootPath);
        Directory.CreateDirectory(_rootPath);
    }

    public async Task<StoredFileDto> UploadAsync(
        IFormFile file,
        string folder,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);
        ValidateFolder(folder);
        ValidateFile(file);

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var now = DateTime.UtcNow;
        var relativeDirectory = Path.Combine(
            folder.ToLowerInvariant(),
            now.ToString("yyyy"),
            now.ToString("MM"));
        var storageKey = Path.Combine(
            relativeDirectory,
            $"{Guid.NewGuid():N}{extension}").Replace('\\', '/');
        var physicalPath = ResolvePhysicalPath(storageKey);
        Directory.CreateDirectory(Path.GetDirectoryName(physicalPath)!);

        try
        {
            await using var output = new FileStream(
                physicalPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                FileOptions.Asynchronous);
            await file.CopyToAsync(output, cancellationToken);
        }
        catch
        {
            if (File.Exists(physicalPath)) File.Delete(physicalPath);
            throw;
        }

        return new StoredFileDto
        {
            StorageKey = storageKey,
            OriginalFileName = Path.GetFileName(file.FileName),
            ContentType = file.ContentType,
            Extension = extension,
            FileSize = file.Length
        };
    }

    public Task<StoredFileDownloadDto> OpenReadAsync(
        string storageKey,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var physicalPath = ResolvePhysicalPath(storageKey);
        if (!File.Exists(physicalPath))
            throw new KeyNotFoundException("Stored file was not found.");
        var extension = Path.GetExtension(physicalPath).ToLowerInvariant();
        var contentType = AllowedMimeTypes.TryGetValue(extension, out var types)
            ? types[0]
            : "application/octet-stream";
        StoredFileDownloadDto result = new()
        {
            Content = new FileStream(
                physicalPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                81920,
                FileOptions.Asynchronous),
            ContentType = contentType,
            DownloadFileName = $"document{extension}"
        };
        return Task.FromResult(result);
    }

    public Task DeleteAsync(
        string storageKey,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var physicalPath = ResolvePhysicalPath(storageKey);
        if (File.Exists(physicalPath)) File.Delete(physicalPath);
        return Task.CompletedTask;
    }

    private void ValidateFile(IFormFile file)
    {
        if (file.Length <= 0)
            throw new ArgumentException("The uploaded file is empty.", nameof(file));
        if (file.Length > _options.MaximumFileSizeBytes)
            throw new ArgumentOutOfRangeException(
                nameof(file),
                $"File size cannot exceed {_options.MaximumFileSizeBytes} bytes.");
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!_options.AllowedExtensions.Contains(
                extension,
                StringComparer.OrdinalIgnoreCase) ||
            !AllowedMimeTypes.TryGetValue(extension, out var mimeTypes) ||
            !mimeTypes.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException(
                "Only PDF, JPG, JPEG, and PNG files are permitted.",
                nameof(file));
        ValidateFileSignature(file, extension);
    }

    private static void ValidateFileSignature(IFormFile file, string extension)
    {
        Span<byte> header = stackalloc byte[8];
        using var stream = file.OpenReadStream();
        var read = stream.Read(header);
        if (stream.CanSeek)
        {
            stream.Seek(0, SeekOrigin.Begin);
        }

        var validSignature = extension switch
        {
            ".pdf" => read >= 5 &&
                header[0] == 0x25 &&
                header[1] == 0x50 &&
                header[2] == 0x44 &&
                header[3] == 0x46 &&
                header[4] == 0x2D,
            ".jpg" or ".jpeg" => read >= 3 &&
                header[0] == 0xFF &&
                header[1] == 0xD8 &&
                header[2] == 0xFF,
            ".png" => read >= 8 &&
                header[0] == 0x89 &&
                header[1] == 0x50 &&
                header[2] == 0x4E &&
                header[3] == 0x47 &&
                header[4] == 0x0D &&
                header[5] == 0x0A &&
                header[6] == 0x1A &&
                header[7] == 0x0A,
            _ => false
        };

        if (!validSignature)
        {
            throw new ArgumentException(
                "The uploaded file content does not match its declared file type.",
                nameof(file));
        }
    }

    private static void ValidateFolder(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder) ||
            !AllowedFolders.Contains(folder))
            throw new ArgumentException("Unsupported storage folder.", nameof(folder));
    }

    private string ResolvePhysicalPath(string storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey) ||
            Path.IsPathRooted(storageKey))
            throw new ArgumentException("Invalid storage key.", nameof(storageKey));
        var normalizedKey = storageKey.Replace('/', Path.DirectorySeparatorChar);
        var path = Path.GetFullPath(Path.Combine(_rootPath, normalizedKey));
        var rootPrefix = _rootPath.TrimEnd(Path.DirectorySeparatorChar) +
            Path.DirectorySeparatorChar;
        if (!path.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Storage path traversal was rejected.");
        return path;
    }
}
