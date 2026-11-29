namespace backend.Modules.Identity;

/// <summary>
/// Defines canonical system-role names used for authentication,
/// authorization, and dashboard routing.
/// </summary>
public static class AuthRoles
{
    /// <summary>
    /// Government super-administrator role for the Phase 1 platform.
    /// </summary>
    public const string GovernmentSuperAdmin =
        "GOVERNMENT_SUPER_ADMIN";

    /// <summary>
    /// Government officer role for Phase 1 review and monitoring work.
    /// </summary>
    public const string GovernmentOfficer =
        "GOVERNMENT_OFFICER";

    /// <summary>
    /// Organization administrator role for the Phase 1 platform.
    /// </summary>
    public const string OrganizationAdmin =
        "ORGANIZATION_ADMIN";

    /// <summary>
    /// Organization member role for limited Phase 1 operational access.
    /// </summary>
    public const string OrganizationMember =
        "ORGANIZATION_MEMBER";

    // Legacy role identifiers remain supported for existing assignments. The
    // policy configuration explicitly maps only verified equivalents below.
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

}
