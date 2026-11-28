using backend.Security;
using backend.Services.Infrastructure;

namespace backend.Services.Government;

public interface IGovernmentAccessGuard
{
    Guid RequireGovernmentUser();
}

public sealed class GovernmentAccessGuard : IGovernmentAccessGuard
{
    private readonly ICurrentUserService _currentUser;

    public GovernmentAccessGuard(ICurrentUserService currentUser)
    {
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
    }

    public Guid RequireGovernmentUser()
    {
        if (!_currentUser.IsAuthenticated ||
            !string.Equals(_currentUser.Role, AuthRoles.GovernmentUser, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Government-user access is required.");
        }

        return _currentUser.UserId;
    }
}
