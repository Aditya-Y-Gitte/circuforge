using System.Globalization;
using System.Net.Mail;

namespace backend.ConsoleApp.Prompts;

public static class ConsolePrompt
{
    public static string Required(string label)
    {
        while (true)
        {
            System.Console.Write($"{label}: ");
            var value = ReadLine().Trim();
            if (!string.IsNullOrWhiteSpace(value)) return value;
            WriteError($"{label} is required.");
        }
    }

    public static string Optional(string label, string? current = null)
    {
        System.Console.Write(current is null ? $"{label} (optional): " : $"{label} [{current}]: ");
        var value = ReadLine();
        return string.IsNullOrWhiteSpace(value) ? current ?? string.Empty : value.Trim();
    }

    public static string RequiredEmail(string label)
    {
        while (true)
        {
            var value = Required(label);
            if (IsEmail(value)) return value;
            WriteError("Enter a valid email address.");
        }
    }

    public static string RequiredPhone(string label)
    {
        while (true)
        {
            var value = Required(label);
            if (IsPhone(value)) return value;
            WriteError("Enter a phone number with at least 7 digits using only digits and + ( ) . - spaces.");
        }
    }

    public static string OptionalEmail(string label, string? current = null)
    {
        while (true)
        {
            var value = Optional(label, current);
            if (string.IsNullOrEmpty(value) || IsEmail(value)) return value;
            WriteError("Enter a valid email address, or leave it blank to keep the current value.");
        }
    }

    public static string OptionalPhone(string label, string? current = null)
    {
        while (true)
        {
            var value = Optional(label, current);
            if (string.IsNullOrEmpty(value) || IsPhone(value)) return value;
            WriteError("Enter a phone number with at least 7 digits using only digits and + ( ) . - spaces.");
        }
    }

    public static string OptionalUrl(string label, string? current = null)
    {
        while (true)
        {
            var value = Optional(label, current);
            if (string.IsNullOrEmpty(value) || IsHttpUrl(value)) return value;
            WriteError("Enter an absolute http:// or https:// URL, or leave it blank to keep the current value.");
        }
    }

    public static string Password(string label)
    {
        System.Console.Write($"{label}: ");
        var chars = new List<char>();
        while (true)
        {
            var key = System.Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter) break;
            if (key.Key == ConsoleKey.Backspace && chars.Count > 0)
            {
                chars.RemoveAt(chars.Count - 1);
                System.Console.Write("\b \b");
            }
            else if (!char.IsControl(key.KeyChar))
            {
                chars.Add(key.KeyChar);
                System.Console.Write('*');
            }
        }
        System.Console.WriteLine();
        return new string(chars.ToArray());
    }

    public static Guid GuidValue(string label)
    {
        while (true)
        {
            if (Guid.TryParse(Required(label), out var value) && value != Guid.Empty) return value;
            WriteError("Enter a valid non-empty GUID.");
        }
    }

    public static Guid? OptionalGuid(string label, Guid? current = null)
    {
        while (true)
        {
            var value = Optional(label, current?.ToString());
            if (string.IsNullOrWhiteSpace(value)) return current;
            if (Guid.TryParse(value, out var guid) && guid != Guid.Empty) return guid;
            WriteError("Enter a valid non-empty GUID, or leave it blank to keep the current value.");
        }
    }

    public static int IntValue(string label, int? current = null, int min = 0, int max = int.MaxValue)
    {
        while (true)
        {
            var text = Optional(label, current?.ToString(CultureInfo.InvariantCulture));
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) &&
                value >= min && value <= max) return value;
            WriteError($"Enter a whole number between {min} and {max}.");
        }
    }

    public static DateTime DateValue(
        string label,
        DateTime? min = null,
        DateTime? max = null)
    {
        while (true)
        {
            System.Console.Write($"{label} (YYYY-MM-DD): ");
            var text = ReadLine().Trim();
            if (DateTime.TryParseExact(
                    text,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal |
                    DateTimeStyles.AdjustToUniversal,
                    out var value) &&
                (!min.HasValue || value.Date >= min.Value.Date) &&
                (!max.HasValue || value.Date <= max.Value.Date))
            {
                return value;
            }

            var range = min.HasValue && max.HasValue
                ? $" between {min.Value:yyyy-MM-dd} and {max.Value:yyyy-MM-dd}"
                : min.HasValue
                    ? $" on or after {min.Value:yyyy-MM-dd}"
                    : max.HasValue
                        ? $" on or before {max.Value:yyyy-MM-dd}"
                        : string.Empty;
            WriteError($"Enter a valid date in YYYY-MM-DD format{range}.");
        }
    }

    public static decimal DecimalValue(
        string label,
        decimal? current = null,
        decimal? min = null,
        decimal? max = null)
    {
        while (true)
        {
            var text = Optional(label, current?.ToString(CultureInfo.InvariantCulture));
            if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) &&
                IsInRange(value, min, max)) return value;
            WriteError(DecimalRangeMessage(min, max));
        }
    }

    public static decimal? NullableDecimal(
        string label,
        decimal? current = null,
        decimal? min = null,
        decimal? max = null)
    {
        while (true)
        {
            var text = Optional(label, current?.ToString(CultureInfo.InvariantCulture));
            if (string.IsNullOrEmpty(text)) return current;
            if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) &&
                IsInRange(value, min, max)) return value;
            WriteError(DecimalRangeMessage(min, max));
        }
    }

    public static bool Confirm(string label, bool defaultValue = true)
    {
        while (true)
        {
            System.Console.Write($"{label} [{(defaultValue ? "Y/n" : "y/N")}]: ");
            var value = ReadLine().Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(value)) return defaultValue;
            if (value is "y" or "yes") return true;
            if (value is "n" or "no") return false;
            WriteError("Enter yes or no.");
        }
    }

    public static int Menu(string title, params string[] options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(options);
        if (options.Length == 0)
        {
            throw new ArgumentException("At least one menu option is required.", nameof(options));
        }

        while (true)
        {
            System.Console.WriteLine();
            System.Console.ForegroundColor = ConsoleColor.Cyan;
            System.Console.WriteLine($" {title}");
            System.Console.ResetColor();
            System.Console.WriteLine(
                $"  Choose an option by number. 0 selects \"{options[0]}\".");
            System.Console.WriteLine();
            for (var index = 0; index < options.Length; index++)
            {
                System.Console.WriteLine($"  {index}. {options[index]}");
            }

            System.Console.WriteLine();
            System.Console.Write("Your choice: ");
            if (int.TryParse(ReadLine(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var selected) &&
                selected >= 0 && selected < options.Length) return selected;
            WriteError("Enter one of the displayed option numbers.");
        }
    }

    private static string ReadLine() =>
        System.Console.ReadLine()
        ?? throw new EndOfStreamException("Console input has ended.");

    private static bool IsEmail(string value) =>
        MailAddress.TryCreate(value, out var address) &&
        string.Equals(address.Address, value, StringComparison.OrdinalIgnoreCase);

    private static bool IsPhone(string value) =>
        value.Length <= 30 &&
        value.Count(char.IsDigit) >= 7 &&
        value.All(character =>
            char.IsDigit(character) ||
            character is '+' or '(' or ')' or '.' or '-' or ' ');

    private static bool IsHttpUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static bool IsInRange(decimal value, decimal? min, decimal? max) =>
        (!min.HasValue || value >= min.Value) &&
        (!max.HasValue || value <= max.Value);

    private static string DecimalRangeMessage(decimal? min, decimal? max)
    {
        if (min.HasValue && max.HasValue)
        {
            return $"Enter a valid decimal number between {min.Value} and {max.Value}.";
        }

        if (min.HasValue)
        {
            return $"Enter a valid decimal number greater than or equal to {min.Value}.";
        }

        if (max.HasValue)
        {
            return $"Enter a valid decimal number less than or equal to {max.Value}.";
        }

        return "Enter a valid decimal number.";
    }

    private static void WriteError(string text)
    {
        System.Console.ForegroundColor = ConsoleColor.Red;
        System.Console.WriteLine(text);
        System.Console.ResetColor();
    }
}
