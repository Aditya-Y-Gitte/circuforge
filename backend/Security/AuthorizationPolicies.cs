namespace backend.Security;

/// <summary>
/// Central names for the application's authorization policies.
/// </summary>
public static class AuthorizationPolicies
{
    public const string GovernmentAccess = "GovernmentAccess";
    public const string GovernmentSuperAdmin = "GovernmentSuperAdmin";
    public const string GovernmentOfficer = "GovernmentOfficer";
    public const string OrganizationAdmin = "OrganizationAdmin";
    public const string PasswordResetAdministration =
        "PasswordResetAdministration";
    public const string OrganizationOperationalAccess =
        "OrganizationOperationalAccess";
}
