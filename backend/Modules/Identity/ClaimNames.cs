namespace backend.Modules.Identity;

/// <summary>
/// Defines custom JWT claim names used consistently by token generation
/// and current-user resolution.
/// </summary>
public static class ClaimNames
{
    /// <summary>Contains the Industry associated with the authenticated user.</summary>
    public const string OrganizationId = "industryId";

    /// <summary>Contains the role selected for the current authenticated session.</summary>
    public const string SelectedRole = "role";
}
