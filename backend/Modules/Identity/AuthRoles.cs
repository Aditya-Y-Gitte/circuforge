namespace backend.Modules.Identity;

/// <summary>
/// Defines the only supported authentication roles.
/// </summary>
public static class AuthRoles
{
    public const string SuperAdmin = "SUPER_ADMIN";

    public const string IndustryAdmin = "INDUSTRY_ADMIN";

    public const string GovernmentUser = "GOVERNMENT_USER";

    public static bool IsSupported(string? roleName) =>
        string.Equals(
            roleName,
            SuperAdmin,
            StringComparison.OrdinalIgnoreCase) ||
        string.Equals(
            roleName,
            IndustryAdmin,
            StringComparison.OrdinalIgnoreCase) ||
        string.Equals(
            roleName,
            GovernmentUser,
            StringComparison.OrdinalIgnoreCase);
}
