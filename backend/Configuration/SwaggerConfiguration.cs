using Asp.Versioning.ApiExplorer;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace backend.Configuration;

public static class SwaggerConfiguration
{
    public static IServiceCollection AddSwaggerConfiguration(
        this IServiceCollection services)
    {
        services.AddSwaggerGen();
        services.ConfigureOptions<ConfigureSwaggerOptions>();

        return services;
    }

    public static void UseSwaggerConfiguration(this WebApplication app)
    {
        app.UseSwagger();

        var versionProvider = app.Services
            .GetRequiredService<IApiVersionDescriptionProvider>();

        app.UseSwaggerUI(options =>
        {
            foreach (var version in versionProvider.ApiVersionDescriptions)
            {
                options.SwaggerEndpoint(
                    $"/swagger/{version.GroupName}/swagger.json",
                    $"Circuforge API {version.GroupName}");
            }

            options.RoutePrefix = string.Empty;
            options.DocumentTitle = "Circuforge API";
        });
    }

    private sealed class ConfigureSwaggerOptions(
        IApiVersionDescriptionProvider versionProvider)
        : IConfigureOptions<SwaggerGenOptions>
    {
        public void Configure(SwaggerGenOptions options)
        {
            foreach (var version in versionProvider.ApiVersionDescriptions)
            {
                options.SwaggerDoc(
                    version.GroupName,
                    new OpenApiInfo
                    {
                        Title = "Circuforge API",
                        Version = version.ApiVersion.ToString(),
                        Description = version.IsDeprecated
                            ? "This API version is deprecated."
                            : null
                    });
            }
        }
    }
}
