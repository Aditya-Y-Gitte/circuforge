namespace backend.DTOs.Auth;

/// <summary>
/// A short-lived password-reset code shown once to an authorized
/// administrator for secure handoff to the account owner.
/// </summary>
public sealed class AdministrativePasswordResetDto
{
    public Guid UserId { get; set; }
    public string ResetCode { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}
