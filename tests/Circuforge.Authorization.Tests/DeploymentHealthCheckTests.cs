using backend.HealthChecks;
using backend.Services.Storage;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xunit;

namespace Circuforge.Authorization.Tests;

public sealed class DeploymentHealthCheckTests
{
    [Fact]
    public async Task FileStorageHealthCheckVerifiesWritableRootAndCleansProbeFile()
    {
        var rootPath = Path.Combine(
            Path.GetTempPath(),
            $"circuforge-health-{Guid.NewGuid():N}");
        var environment = new TestHostEnvironment
        {
            ContentRootPath = Path.GetTempPath()
        };
        var healthCheck = new FileStorageHealthCheck(
            Options.Create(new FileStorageOptions { RootPath = rootPath }),
            environment);

        try
        {
            var result = await healthCheck.CheckHealthAsync(
                new HealthCheckContext());

            Assert.Equal(HealthStatus.Healthy, result.Status);
            Assert.Empty(Directory.GetFiles(rootPath));
        }
        finally
        {
            if (Directory.Exists(rootPath))
            {
                Directory.Delete(rootPath, recursive: true);
            }
        }
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";
        public string ApplicationName { get; set; } = "Circuforge.Tests";
        public string ContentRootPath { get; set; } = string.Empty;
        public IFileProvider ContentRootFileProvider { get; set; } =
            new NullFileProvider();
    }
}
