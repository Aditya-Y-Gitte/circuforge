using backend.Modules.Identity;
using backend.Services.Infrastructure;

namespace backend.Services.Government;

public interface IGovernmentAccessGuard
{
    Guid RequireGovernmentUser();
}

public sealed class GovernmentAccessGuard : IGovernmentAccessGuard
{
    private static readonly HashSet<string> AllowedRoles = new(
        new[]
        {
            AuthRoles.GovernmentSuperAdmin,
            AuthRoles.GovernmentOfficer,
            AuthRoles.SuperAdmin,
            AuthRoles.GovernmentUser
        },
        StringComparer.OrdinalIgnoreCase);

    private readonly ICurrentUserService _currentUser;

    public GovernmentAccessGuard(ICurrentUserService currentUser)
    {
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
    }

    public Guid RequireGovernmentUser()
    {
        if (!_currentUser.IsAuthenticated ||
            !AllowedRoles.Contains(_currentUser.Role))
        {
            throw new UnauthorizedAccessException("Government-user access is required.");
        }

        return _currentUser.UserId;
    }
}
