using backend.Services.Storage;

namespace backend.Configuration;

public static class FileStorageConfiguration
{
    public static IServiceCollection AddFileStorageConfiguration(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        services
            .AddOptions<FileStorageOptions>()
            .Bind(configuration.GetSection(FileStorageOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.RootPath),
                "FileStorage:RootPath must be configured.")
            .Validate(
                options => options.MaximumFileSizeBytes > 0,
                "FileStorage:MaximumFileSizeBytes must be greater than zero.")
            .Validate(
                options => options.AllowedExtensions is { Length: > 0 },
                "FileStorage:AllowedExtensions must contain at least one extension.")
            .Validate(
                options => environment.IsDevelopment() ||
                           Path.IsPathFullyQualified(options.RootPath),
                "Production FileStorage:RootPath must be an absolute path to a durable shared volume.")
            .ValidateOnStart();

        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        return services;
    }
}
