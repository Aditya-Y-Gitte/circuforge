namespace backend.Services.Storage;

/// <summary>Configures filesystem-backed application file storage.</summary>
public class FileStorageOptions
{
    public const string SectionName = "FileStorage";
    public string RootPath { get; set; } = "App_Data/uploads";
    public long MaximumFileSizeBytes { get; set; } = 10_485_760;
    public string[] AllowedExtensions { get; set; } =
        new[] { ".pdf", ".jpg", ".jpeg", ".png" };

    public string ResolveRootPath(string contentRootPath)
    {
        if (string.IsNullOrWhiteSpace(RootPath))
        {
            throw new InvalidOperationException(
                "File storage root path is not configured.");
        }

        var path = Path.IsPathRooted(RootPath)
            ? RootPath
            : Path.Combine(contentRootPath, RootPath);
        return Path.GetFullPath(path);
    }
}
