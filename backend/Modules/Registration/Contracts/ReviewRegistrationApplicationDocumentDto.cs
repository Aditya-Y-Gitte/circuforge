namespace backend.Modules.Registration.Contracts;

/// <summary>Government Officer review outcome for an application document.</summary>
public sealed class ReviewRegistrationApplicationDocumentDto
{
    public string Status { get; set; } = string.Empty;
    public string? ApplicantVisibleRemarks { get; set; }
}
