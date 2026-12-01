using System.Security.Cryptography;
using backend.Services.Auth;

namespace backend.Data.Seed;

internal static class DemoPasswordGenerator
{
    private const int PasswordLength = 24;
    private const string Uppercase = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Lowercase = "abcdefghijkmnopqrstuvwxyz";
    private const string Digits = "23456789";
    private const string Symbols = "!@#$%_-+";
    private const string AllCharacters =
        Uppercase + Lowercase + Digits + Symbols;

    public static string Generate()
    {
        var characters = new char[PasswordLength];
        characters[0] = Select(Uppercase);
        characters[1] = Select(Lowercase);
        characters[2] = Select(Digits);
        characters[3] = Select(Symbols);

        for (var index = 4; index < characters.Length; index++)
        {
            characters[index] = Select(AllCharacters);
        }

        for (var index = characters.Length - 1; index > 0; index--)
        {
            var swapIndex = RandomNumberGenerator.GetInt32(index + 1);
            (characters[index], characters[swapIndex]) =
                (characters[swapIndex], characters[index]);
        }

        var password = new string(characters);
        new PasswordPolicyService().Validate(password);
        return password;
    }

    private static char Select(string characters) =>
        characters[RandomNumberGenerator.GetInt32(characters.Length)];
}

public sealed record SeededAccountCredential(string Email, string Password);
