namespace backend.Services.Storage;

/// <summary>Configures local application file storage.</summary>
public class FileStorageOptions
{
    public const string SectionName = "FileStorage";
    public string RootPath { get; set; } = "App_Data/uploads";
    public long MaximumFileSizeBytes { get; set; } = 10_485_760;
    public string[] AllowedExtensions { get; set; } =
        new[] { ".pdf", ".jpg", ".jpeg", ".png" };
}
