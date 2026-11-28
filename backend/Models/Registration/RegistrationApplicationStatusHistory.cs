using backend.Models.Common;
using backend.Models.Identity;

namespace backend.Models.Registration;

/// <summary>
/// Immutable status-transition record for a registration application.
/// </summary>
public sealed class RegistrationApplicationStatusHistory : BaseEntity
{
    public Guid RegistrationApplicationId { get; set; }

    public RegistrationApplication RegistrationApplication { get; set; } = null!;

    public string? PreviousStatus { get; set; }

    public string NewStatus { get; set; } = string.Empty;

    /// <summary>
    /// Applicant-visible explanation when a transition needs one. Internal
    /// officer notes are deliberately stored separately in a later workflow.
    /// </summary>
    public string? ApplicantVisibleRemarks { get; set; }

    public Guid? ChangedByUserId { get; set; }

    public User? ChangedByUser { get; set; }
}
