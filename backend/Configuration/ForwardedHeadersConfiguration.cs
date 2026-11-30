using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace backend.Configuration;

public static class ForwardedHeadersConfiguration
{
    public static IServiceCollection AddForwardedHeadersConfiguration(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var configuredProxies = configuration
            .GetSection("ForwardedHeaders:KnownProxies")
            .Get<string[]>() ?? Array.Empty<string>();
        var knownProxies = new List<IPAddress>();

        foreach (var proxyAddress in configuredProxies)
        {
            if (!IPAddress.TryParse(proxyAddress, out var address))
            {
                throw new InvalidOperationException(
                    "ForwardedHeaders:KnownProxies must contain valid IP addresses.");
            }

            knownProxies.Add(address);
        }

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders =
                ForwardedHeaders.XForwardedFor |
                ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;
            foreach (var address in knownProxies)
            {
                options.KnownProxies.Add(address);
            }
        });

        return services;
    }
}
