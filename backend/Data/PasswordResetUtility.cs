namespace backend.Data;

using backend.Models.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

public static class PasswordResetUtility
{
    public static async Task ResetPasswordAsync(
        IServiceProvider services,
        string email)
    {
        using var scope = services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

        var passwordHasher = new PasswordHasher<User>();

        var normalizedEmail = email
            .Trim()
            .ToLowerInvariant();

        var user = await dbContext.Users
            .FirstOrDefaultAsync(existingUser =>
                existingUser.Email.ToLower() == normalizedEmail);

        if (user is null)
        {
            WriteError($"User not found: {email}");
            return;
        }

        Console.WriteLine();
        Console.WriteLine("--------------------------------------");
        Console.WriteLine("Circuforge Console Password Reset");
        Console.WriteLine("--------------------------------------");
        Console.WriteLine($"User: {user.Email}");
        Console.WriteLine();

        var newPassword = ReadHiddenPassword(
            "Enter new password: ");

        Console.WriteLine();

        var confirmPassword = ReadHiddenPassword(
            "Confirm new password: ");

        Console.WriteLine();

        if (newPassword != confirmPassword)
        {
            WriteError(
                "New password and confirm password do not match.");

            return;
        }

        var validationErrors =
            ValidatePassword(newPassword);

        if (validationErrors.Count > 0)
        {
            WriteError("Password validation failed:");

            foreach (var error in validationErrors)
            {
                Console.WriteLine($"- {error}");
            }

            return;
        }

        /*
         * Hash the password using ASP.NET Core's built-in
         * PasswordHasher<TUser>.
         *
         * Never save newPassword directly in the database.
         */
        user.PasswordHash = passwordHasher.HashPassword(
            user,
            newPassword);

        /*
         * Revoke existing login sessions.
         *
         * This assumes RefreshToken has UserId and that
         * User.Id and RefreshToken.UserId use the same type.
         */
        var refreshTokens = await dbContext.RefreshTokens
            .Where(token => token.UserId == user.Id)
            .ToListAsync();

        dbContext.RefreshTokens.RemoveRange(refreshTokens);

        await dbContext.SaveChangesAsync();

        Console.ForegroundColor = ConsoleColor.Green;

        Console.WriteLine(
            $"Password reset successful for {user.Email}.");

        Console.WriteLine(
            $"{refreshTokens.Count} refresh token(s) removed.");

        Console.ResetColor();
    }

    private static string ReadHiddenPassword(
        string prompt)
    {
        Console.Write(prompt);

        var passwordCharacters = new List<char>();

        while (true)
        {
            var key = Console.ReadKey(
                intercept: true);

            if (key.Key == ConsoleKey.Enter)
            {
                break;
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (passwordCharacters.Count > 0)
                {
                    passwordCharacters.RemoveAt(
                        passwordCharacters.Count - 1);

                    Console.Write("\b \b");
                }

                continue;
            }

            /*
             * Ignore control characters such as arrows,
             * Escape and function keys.
             */
            if (char.IsControl(key.KeyChar))
            {
                continue;
            }

            passwordCharacters.Add(key.KeyChar);
            Console.Write("*");
        }

        return new string(
            passwordCharacters.ToArray());
    }

    private static List<string> ValidatePassword(
        string password)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(password))
        {
            errors.Add(
                "Password cannot be empty.");

            return errors;
        }

        if (password.Length < 8)
        {
            errors.Add(
                "Password must contain at least 8 characters.");
        }

        if (!password.Any(char.IsUpper))
        {
            errors.Add(
                "Password must contain at least one uppercase letter.");
        }

        if (!password.Any(char.IsLower))
        {
            errors.Add(
                "Password must contain at least one lowercase letter.");
        }

        if (!password.Any(char.IsDigit))
        {
            errors.Add(
                "Password must contain at least one number.");
        }

        if (!password.Any(character =>
                !char.IsLetterOrDigit(character)))
        {
            errors.Add(
                "Password must contain at least one special character.");
        }

        return errors;
    }

    private static void WriteError(
        string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(message);
        Console.ResetColor();
    }
}