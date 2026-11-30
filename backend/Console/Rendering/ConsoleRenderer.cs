using backend.DTOs.Industry;

namespace backend.ConsoleApp.Rendering;

public static class ConsoleRenderer
{
    public static void Header(string title)
    {
        System.Console.Clear();
        System.Console.ForegroundColor = ConsoleColor.Cyan;
        System.Console.WriteLine(new string('=', Math.Max(32, title.Length)));
        System.Console.WriteLine(title);
        System.Console.WriteLine(new string('=', Math.Max(32, title.Length)));
        System.Console.ResetColor();
    }

    public static void Success(string message)
    {
        System.Console.ForegroundColor = ConsoleColor.Green;
        System.Console.WriteLine($"\nSUCCESS: {message}");
        System.Console.ResetColor();
    }

    public static void Error(Exception exception)
    {
        System.Console.ForegroundColor = ConsoleColor.Red;
        System.Console.WriteLine($"\nERROR: {exception.GetBaseException().Message}");
        System.Console.ResetColor();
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
