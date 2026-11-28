using backend.Security;
using backend.Services.Infrastructure;

namespace backend.Services.Government;

public interface IGovernmentAccessGuard
{
    Guid RequireGovernmentUser();
}

public sealed class GovernmentAccessGuard : IGovernmentAccessGuard
{
    private static readonly HashSet<string> GovernmentRoles = new(
        StringComparer.OrdinalIgnoreCase)
        {
            AuthRoles.GovernmentSuperAdmin,
            AuthRoles.GovernmentOfficer,
            AuthRoles.SuperAdmin,
            AuthRoles.GovernmentUser
        };

    private readonly ICurrentUserService _currentUser;

    public GovernmentAccessGuard(ICurrentUserService currentUser)
    {
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
    }

    public Guid RequireGovernmentUser()
    {
        if (!_currentUser.IsAuthenticated ||
            !GovernmentRoles.Contains(_currentUser.Role))
        {
            throw new UnauthorizedAccessException("Government-user access is required.");
        }

        return _currentUser.UserId;
    }
}
