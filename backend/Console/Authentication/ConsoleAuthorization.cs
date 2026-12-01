using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace backend.ConsoleApp.Authentication;

public static class ConsoleAuthorization
{
    public static async Task RequirePolicyAsync(
        IServiceProvider services,
        string policy)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(policy);

        var context = services.GetRequiredService<IHttpContextAccessor>().HttpContext;
        if (context is null)
        {
            throw new UnauthorizedAccessException(
                "The authenticated console context is unavailable.");
        }

        var authorization = services.GetRequiredService<IAuthorizationService>();
        var result = await authorization.AuthorizeAsync(context.User, policy);
        if (!result.Succeeded)
        {
            throw new UnauthorizedAccessException(
                $"Your account is not authorized to use the {policy} service.");
        }
    }
}
