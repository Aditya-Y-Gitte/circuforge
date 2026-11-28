namespace backend.Security;

/// <summary>
/// Defines canonical system-role names used for authentication,
/// authorization, and dashboard routing.
/// </summary>
public static class AuthRoles
{
    /// <summary>
    /// Platform-level administrator role.
    /// </summary>
    public const string SuperAdmin =
        "SUPER_ADMIN";

    /// <summary>
    /// Administrator role for an industry organization.
    /// </summary>
    public const string IndustryAdmin =
        "INDUSTRY_ADMIN";

    /// <summary>
    /// Plant-level operational user role.
    /// </summary>
    public const string PlantUser =
        "PLANT_USER";

    /// <summary>
    /// Government portal user role.
    /// </summary>
    public const string GovernmentUser =
        "GOVERNMENT_USER";

    /// <summary>
    /// Compliance-review and compliance-management role.
    /// </summary>
    public const string ComplianceOfficer =
        "COMPLIANCE_OFFICER";

    /// <summary>
    /// Read-only application user role.
    /// </summary>
    public const string Viewer =
        "VIEWER";

    /// <summary>
    /// Gets all supported role names.
    /// </summary>
    public static IReadOnlyCollection<string> All { get; }
        = new[]
        {
            SuperAdmin,
            IndustryAdmin,
            PlantUser,
            GovernmentUser,
            ComplianceOfficer,
            Viewer
        };
}