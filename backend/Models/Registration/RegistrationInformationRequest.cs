using backend.Models.Common;
using backend.Models.Identity;

namespace backend.Models.Registration;

/// <summary>
/// A government request for applicant clarification or replacement material.
/// Workflow endpoints are introduced in a later registration batch.
/// </summary>
public sealed class RegistrationInformationRequest : AuditableEntity
{
    public Guid RegistrationApplicationId { get; set; }

    public RegistrationApplication RegistrationApplication { get; set; } = null!;

    public string RequestDetails { get; set; } = string.Empty;

    public string Status { get; set; } = "OPEN";

    public string? ApplicantResponse { get; set; }

    public DateTime? RespondedAt { get; set; }

    public Guid RequestedByUserId { get; set; }

    public User RequestedByUser { get; set; } = null!;
}
