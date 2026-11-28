using Microsoft.AspNetCore.Identity;

namespace backend.Helpers;

public static class PasswordHelper
{
    private static readonly PasswordHasher<object> _hasher =
        new();

    public static string HashPassword(
        string password)
    {
        return _hasher.HashPassword(
            null!,
            password);
    }
}