using backend.Services.Storage;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace backend.HealthChecks;

public sealed class FileStorageHealthCheck : IHealthCheck
{
    private readonly FileStorageOptions _options;
    private readonly string _contentRootPath;

    public FileStorageHealthCheck(
        IOptions<FileStorageOptions> options,
        IHostEnvironment environment)
    {
        _options = options.Value;
        _contentRootPath = environment.ContentRootPath;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var rootPath = _options.ResolveRootPath(_contentRootPath);
            Directory.CreateDirectory(rootPath);
            var probePath = Path.Combine(
                rootPath,
                $".health-{Guid.NewGuid():N}.tmp");

            await using (var stream = new FileStream(
                probePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                1,
                FileOptions.Asynchronous | FileOptions.DeleteOnClose))
            {
                await stream.WriteAsync(
                    new byte[] { 0x01 },
                    cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }

            return HealthCheckResult.Healthy(
                "Configured file storage is writable.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy(
                "Configured file storage is unavailable or not writable.",
                exception);
        }
    }
}
