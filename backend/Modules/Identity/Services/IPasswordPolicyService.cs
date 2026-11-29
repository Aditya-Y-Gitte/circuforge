namespace backend.Services.Auth;

/// <summary>
/// Defines the common password policy used by account creation,
/// password reset, and password-change operations.
/// </summary>
public interface IPasswordPolicyService
{
    /// <summary>
    /// Validates a password and throws an argument exception when
    /// it does not meet the required policy.
    /// </summary>
    void Validate(
        string password);
}
