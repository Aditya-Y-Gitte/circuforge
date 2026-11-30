namespace backend.Configuration;

public static class CorsConfiguration
{
    public const string DevelopmentPolicy = "DevelopmentCors";
    public const string ProductionPolicy = "ProductionCors";

    public static IServiceCollection AddCorsConfiguration(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var configuredOrigins = configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>() ?? Array.Empty<string>();

        if (environment.IsDevelopment())
        {
            services.AddCors(options =>
                options.AddPolicy(
                    DevelopmentPolicy,
                    policy => policy
                        .AllowAnyOrigin()
                        .AllowAnyHeader()
                        .AllowAnyMethod()));

            return services;
        }

        var normalizedOrigins = configuredOrigins
            .Where(origin => !string.IsNullOrWhiteSpace(origin))
            .Select(origin => origin.Trim().TrimEnd('/'))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (normalizedOrigins.Length == 0 ||
            normalizedOrigins.Any(origin =>
                !Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                !string.IsNullOrEmpty(uri.UserInfo) ||
                uri.AbsolutePath != "/" ||
                !string.IsNullOrEmpty(uri.Query) ||
                !string.IsNullOrEmpty(uri.Fragment)))
        {
            throw new InvalidOperationException(
                "Production CORS requires one or more valid HTTPS origins in Cors:AllowedOrigins.");
        }

        services.AddCors(options =>
            options.AddPolicy(
                ProductionPolicy,
                policy => policy
                    .WithOrigins(normalizedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()));

        return services;
    }
}
