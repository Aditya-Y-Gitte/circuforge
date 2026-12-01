using backend.DTOs.Industry;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Data.Common;

namespace backend.ConsoleApp.Rendering;

public static class ConsoleRenderer
{
    public static void Table(
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<string>> rows)
    {
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(rows);
        if (headers.Count == 0)
        {
            throw new ArgumentException("At least one table column is required.", nameof(headers));
        }

        var columnWidths = headers
            .Select((header, index) =>
            {
                var values = rows
                    .Where(row => row.Count > index)
                    .Select(row => row[index] ?? "-");
                return Math.Max(
                    header.Length,
                    values.DefaultIfEmpty("-").Max(value => value.Length));
            })
            .ToArray();

        void WriteSeparator()
        {
            System.Console.Write("+");
            foreach (var width in columnWidths)
            {
                System.Console.Write("-");
                System.Console.Write(new string('-', width));
                System.Console.Write("-");
                System.Console.Write("+");
            }
            System.Console.WriteLine();
        }

        void WriteRow(IReadOnlyList<string> values)
        {
            System.Console.Write("|");
            for (var index = 0; index < headers.Count; index++)
            {
                var value = index < values.Count
                    ? values[index]
                    : "-";
                var text = value ?? "-";
                if (text.Length < columnWidths[index])
                {
                    text = text.PadRight(columnWidths[index]);
                }
                System.Console.Write($" {text} ");
                System.Console.Write("|");
            }
            System.Console.WriteLine();
        }

        WriteSeparator();
        WriteRow(headers);
        WriteSeparator();
        foreach (var row in rows)
        {
            WriteRow(row);
        }
        WriteSeparator();
    }

    public static void Header(string title)
    {
        if (!System.Console.IsOutputRedirected)
        {
            System.Console.Clear();
        }

        System.Console.ForegroundColor = ConsoleColor.Cyan;
        System.Console.WriteLine(new string('=', Math.Max(32, title.Length)));
        System.Console.WriteLine(title);
        System.Console.WriteLine(new string('=', Math.Max(32, title.Length)));
        System.Console.ResetColor();
        System.Console.WriteLine();
    }

    public static void Instruction(string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        System.Console.ForegroundColor = ConsoleColor.DarkGray;
        System.Console.WriteLine(message);
        System.Console.ResetColor();
        System.Console.WriteLine();
    }

    public static void Success(string message)
    {
        System.Console.ForegroundColor = ConsoleColor.Green;
        System.Console.WriteLine($"\nSUCCESS: {message}");
        System.Console.ResetColor();
    }

    public static void Error(
        Exception exception,
        string? supportReference = null)
    {
        ArgumentNullException.ThrowIfNull(exception);

        System.Console.ForegroundColor = ConsoleColor.Red;
        System.Console.WriteLine(
            $"\nERROR: {GetUserFacingErrorMessage(exception)}");
        System.Console.ResetColor();

        if (!string.IsNullOrWhiteSpace(supportReference))
        {
            System.Console.WriteLine(
                $"If the problem persists, contact support with reference {supportReference}.");
        }
    }

    private static string GetUserFacingErrorMessage(Exception exception)
    {
        var postgresException = FindException<PostgresException>(exception);
        if (postgresException?.SqlState == PostgresErrorCodes.UndefinedColumn)
        {
            return "The application database is missing a required field. " +
                "Ask an administrator to apply the pending database migrations, then retry.";
        }

        if (FindException<DbException>(exception) is not null ||
            FindException<DbUpdateException>(exception) is not null)
        {
            return "The database could not complete this request. Please try again later.";
        }

        var baseException = exception.GetBaseException();
        return baseException switch
        {
            ArgumentException or
            UnauthorizedAccessException or
            KeyNotFoundException or
            InvalidOperationException or
            FileNotFoundException or
            DirectoryNotFoundException or
            IOException => baseException.Message,
            TimeoutException =>
                "The operation took too long to complete. Please try again.",
            OperationCanceledException =>
                "The operation was canceled. Check the current status before retrying.",
            _ =>
                "Something went wrong while completing this request. Please try again."
        };
    }

    private static TException? FindException<TException>(
        Exception exception)
        where TException : Exception
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is TException matchedException)
            {
                return matchedException;
            }
        }

        return null;
    }

    public static async Task<T> WithLoadingAsync<T>(
        string operation,
        Func<Task<T>> action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(operation);
        ArgumentNullException.ThrowIfNull(action);

        System.Console.ForegroundColor = ConsoleColor.DarkGray;
        System.Console.Write($"\n{operation}... ");
        System.Console.ResetColor();

        var completed = false;
        try
        {
            var result = await action();
            completed = true;
            return result;
        }
        finally
        {
            System.Console.ForegroundColor =
                completed ? ConsoleColor.Green : ConsoleColor.Red;
            System.Console.WriteLine(completed ? "done" : "failed");
            System.Console.ResetColor();
        }
    }

    public static async Task WithLoadingAsync(
        string operation,
        Func<Task> action)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(operation);
        ArgumentNullException.ThrowIfNull(action);

        System.Console.ForegroundColor = ConsoleColor.DarkGray;
        System.Console.Write($"\n{operation}... ");
        System.Console.ResetColor();

        var completed = false;
        try
        {
            await action();
            completed = true;
        }
        finally
        {
            System.Console.ForegroundColor =
                completed ? ConsoleColor.Green : ConsoleColor.Red;
            System.Console.WriteLine(completed ? "done" : "failed");
            System.Console.ResetColor();
        }
    }

    public static void Profile(IndustryProfileDto profile)
    {
        Row("Organization ID", profile.OrganizationId);
        Row("Company", profile.CompanyName);
        Row("Registration ID", profile.RegistrationId);
        Row("GSTIN", profile.GSTIN);
        Row("CIN", profile.CIN);
        Row("Email", profile.Email);
        Row("Phone", profile.Phone);
        Row("Website", profile.Website);
        Row("Address", profile.RegisteredAddress);
        Row("Founded Year", profile.FoundedYear);
        Row("Employees", profile.EmployeeCount);
        Row("Status", profile.Status);
        Row("Sector", $"{profile.SectorName} ({profile.SectorId})");

        if (profile.PrimaryContact is not null)
        {
            System.Console.ForegroundColor = ConsoleColor.Yellow;
            System.Console.WriteLine("\nPrimary Contact");
            System.Console.ResetColor();
            Row("Name", profile.PrimaryContact.FullName);
            Row("Designation", profile.PrimaryContact.Designation);
            Row("Email", profile.PrimaryContact.Email);
            Row("Phone", profile.PrimaryContact.Phone);
        }

        if (profile.ESGProfile is not null)
        {
            System.Console.ForegroundColor = ConsoleColor.Yellow;
            System.Console.WriteLine("\nESG Profile");
            System.Console.ResetColor();
            Row("Reporting Year", profile.ESGProfile.ReportingYear);
            Row("Net Zero Target", profile.ESGProfile.NetZeroTargetYear);
            Row("Waste Recovery", $"{profile.ESGProfile.WasteRecoveryActual}% / {profile.ESGProfile.WasteRecoveryTarget}%");
            Row("Carbon Reduction", $"{profile.ESGProfile.CarbonReductionActual}% / {profile.ESGProfile.CarbonReductionTarget}%");
            Row("Renewable Energy", $"{profile.ESGProfile.RenewableEnergyActual}% / {profile.ESGProfile.RenewableEnergyTarget}%");
            Row("Water Recycling", $"{profile.ESGProfile.WaterRecyclingActual}% / {profile.ESGProfile.WaterRecyclingTarget}%");
        }
    }

    public static void Pause()
    {
        System.Console.ForegroundColor = ConsoleColor.DarkGray;
        System.Console.WriteLine("\nPress Enter to continue...");
        System.Console.ResetColor();
        System.Console.ReadLine();
    }

    private static void Row(string label, object? value) =>
        System.Console.WriteLine($"{label,-20}: {value ?? "-"}");
}
