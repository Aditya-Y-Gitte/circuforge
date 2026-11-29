namespace backend.Modules.Registration.Contracts;

/// <summary>
/// Identifies the operational records created when a registration application
/// is approved. No user account is created by this workflow.
/// </summary>
public sealed class RegistrationApplicationApprovalDto
{
    public Guid RegistrationApplicationId { get; init; }
    public Guid IndustryId { get; init; }
    public Guid PlantId { get; init; }
    public Guid ContactPersonId { get; init; }
    public string IndustryRegistrationId { get; init; } = string.Empty;
}
