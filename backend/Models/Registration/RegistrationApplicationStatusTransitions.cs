namespace backend.Models.Registration;

/// <summary>
/// Defines the allowed lifecycle transitions for registration applications.
/// Terminal states have no outgoing transitions.
/// </summary>
public static class RegistrationApplicationStatusTransitions
{
    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>>
        AllowedTransitions = new Dictionary<string, IReadOnlySet<string>>(
            StringComparer.Ordinal)
        {
            [RegistrationApplicationStatuses.Submitted] = new HashSet<string>(
                StringComparer.Ordinal)
            {
                RegistrationApplicationStatuses.UnderReview
            },
            [RegistrationApplicationStatuses.UnderReview] = new HashSet<string>(
                StringComparer.Ordinal)
            {
                RegistrationApplicationStatuses.MoreInformationRequired,
                RegistrationApplicationStatuses.Approved,
                RegistrationApplicationStatuses.Rejected
            },
            [RegistrationApplicationStatuses.MoreInformationRequired] =
                new HashSet<string>(StringComparer.Ordinal)
                {
                    RegistrationApplicationStatuses.UnderReview
                },
            [RegistrationApplicationStatuses.Approved] = new HashSet<string>(
                StringComparer.Ordinal),
            [RegistrationApplicationStatuses.Rejected] = new HashSet<string>(
                StringComparer.Ordinal),
            [RegistrationApplicationStatuses.Withdrawn] = new HashSet<string>(
                StringComparer.Ordinal)
        };

    /// <summary>
    /// Returns whether a proposed status change is part of the lifecycle.
    /// </summary>
    public static bool CanTransition(string? currentStatus, string? nextStatus) =>
        !string.IsNullOrWhiteSpace(currentStatus) &&
        !string.IsNullOrWhiteSpace(nextStatus) &&
        AllowedTransitions.TryGetValue(currentStatus, out var allowed) &&
        allowed.Contains(nextStatus);
}
