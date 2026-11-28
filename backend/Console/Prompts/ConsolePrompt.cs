using System.Globalization;

namespace backend.ConsoleApp.Prompts;

public static class ConsolePrompt
{
    public static string Required(string label)
    {
        while (true)
        {
            System.Console.Write($"{label}: ");
            var value = System.Console.ReadLine()?.Trim();
            if (!string.IsNullOrWhiteSpace(value)) return value;
            WriteError($"{label} is required.");
        }
    }

    public static string Optional(string label, string? current = null)
    {
        System.Console.Write(current is null ? $"{label} (optional): " : $"{label} [{current}]: ");
        var value = System.Console.ReadLine();
        return string.IsNullOrWhiteSpace(value) ? current ?? string.Empty : value.Trim();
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

    public static int IntValue(string label, int? current = null, int min = 0, int max = int.MaxValue)
    {
        while (true)
        {
            var text = Optional(label, current?.ToString(CultureInfo.InvariantCulture));
            if (int.TryParse(text, out var value) && value >= min && value <= max) return value;
            WriteError($"Enter a whole number between {min} and {max}.");
        }
    }

    public static decimal DecimalValue(string label, decimal? current = null)
    {
        while (true)
        {
            var text = Optional(label, current?.ToString(CultureInfo.InvariantCulture));
            if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)) return value;
            WriteError("Enter a valid decimal number.");
        }
    }

    public static decimal? NullableDecimal(string label, decimal? current = null)
    {
        System.Console.Write(current.HasValue ? $"{label} [{current.Value}]: " : $"{label} (optional): ");
        var text = System.Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(text)) return current;
        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
            ? value
            : NullableDecimal(label, current);
    }

    public static bool Confirm(string label, bool defaultValue = true)
    {
        System.Console.Write($"{label} [{(defaultValue ? "Y/n" : "y/N")}]: ");
        var value = System.Console.ReadLine()?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(value)) return defaultValue;
        return value is "y" or "yes";
    }

    public static int Menu(string title, params string[] options)
    {
        while (true)
        {
            System.Console.ForegroundColor = ConsoleColor.Cyan;
            System.Console.WriteLine($"\n{title}");
            System.Console.ResetColor();
            for (var index = 0; index < options.Length; index++)
                System.Console.WriteLine($"{index}. {options[index]}");
            System.Console.Write("Select option: ");
            if (int.TryParse(System.Console.ReadLine(), out var selected) &&
                selected >= 0 && selected < options.Length) return selected;
            WriteError("Select one of the displayed options.");
        }
    }

    private static void WriteError(string text)
    {
        System.Console.ForegroundColor = ConsoleColor.Red;
        System.Console.WriteLine(text);
        System.Console.ResetColor();
    }
}
