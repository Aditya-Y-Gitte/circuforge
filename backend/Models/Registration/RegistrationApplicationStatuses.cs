namespace backend.Models.Registration;

/// <summary>
/// Lifecycle states for an organization registration application.
/// These states are intentionally independent from operational organization
/// and facility status values.
/// </summary>
public static class RegistrationApplicationStatuses
{
    public const string Submitted = "SUBMITTED";
    public const string UnderReview = "UNDER_REVIEW";
    public const string MoreInformationRequired = "MORE_INFORMATION_REQUIRED";
    public const string Approved = "APPROVED";
    public const string Rejected = "REJECTED";
    public const string Withdrawn = "WITHDRAWN";

    private static readonly HashSet<string> Values = new(
        StringComparer.Ordinal)
        {
            Submitted,
            UnderReview,
            MoreInformationRequired,
            Approved,
            Rejected,
            Withdrawn
        };

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status) && Values.Contains(status);
}
