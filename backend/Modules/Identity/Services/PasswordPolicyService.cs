namespace backend.Services.Auth;

/// <summary>
/// Applies the shared password policy used by registration, password reset,
/// password change, and administrative recovery workflows.
/// </summary>
public sealed class PasswordPolicyService : IPasswordPolicyService
{
    private const int MinimumLength = 12;
    private const int MaximumLength = 128;

    /// <inheritdoc />
    public void Validate(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new ArgumentException("Password is required.", nameof(password));
        }

        if (!string.Equals(password, password.Trim(), StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Password cannot begin or end with whitespace.",
                nameof(password));
        }

        if (password.Length < MinimumLength)
        {
            throw new ArgumentException(
                $"Password must contain at least {MinimumLength} characters.",
                nameof(password));
        }

        if (password.Length > MaximumLength)
        {
            throw new ArgumentException(
                $"Password cannot exceed {MaximumLength} characters.",
                nameof(password));
        }

        if (!password.Any(char.IsUpper))
        {
            throw new ArgumentException(
                "Password must contain at least one uppercase letter.",
                nameof(password));
        }

        if (!password.Any(char.IsLower))
        {
            throw new ArgumentException(
                "Password must contain at least one lowercase letter.",
                nameof(password));
        }

        if (!password.Any(char.IsDigit))
        {
            throw new ArgumentException(
                "Password must contain at least one number.",
                nameof(password));
        }

        if (!password.Any(character => !char.IsLetterOrDigit(character)))
        {
            throw new ArgumentException(
                "Password must contain at least one special character.",
                nameof(password));
        }
    }
}
