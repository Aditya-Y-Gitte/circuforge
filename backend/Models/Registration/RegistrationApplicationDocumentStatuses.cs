namespace backend.Models.Registration;

/// <summary>Document-review states owned by registration applications.</summary>
public static class RegistrationApplicationDocumentStatuses
{
    public const string PendingReview = "PENDING_REVIEW";
    public const string Accepted = "ACCEPTED";
    public const string Rejected = "REJECTED";
    public const string Replaced = "REPLACED";

    public static bool IsReviewOutcome(string? value) =>
        value is Accepted or Rejected;
}
