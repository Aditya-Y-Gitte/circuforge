using backend.Configuration;
using backend.Data;
using backend.Data.Seed;
using backend.Middleware;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var postgresConnectionString =
    DatabaseConfiguration.GetRequiredPostgresConnectionString(
        builder.Configuration);

if (IsCommand(args, "seed-mock-data"))
{
    var options = new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseNpgsql(postgresConnectionString)
        .Options;

    await using var dbContext = new ApplicationDbContext(options);
    var credentials = await MockDataSeeder.SeedAsync(dbContext);

    Console.WriteLine(
        "Circuforge demo data and accounts were seeded successfully.");
    Console.WriteLine(
        "Generated demo credentials (save them now; they are shown only for this run):");
    foreach (var credential in credentials)
    {
        Console.WriteLine($"{credential.Email}: {credential.Password}");
    }

    return;
}

builder.Services.AddBackendServices(
    builder.Configuration,
    builder.Environment,
    postgresConnectionString);

var app = builder.Build();

if (IsCommand(args, "seed-identity"))
{
    var credentials = await IdentitySeeder.SeedAsync(app.Services);

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine(
        "Roles and initial platform users were seeded successfully.");
    if (credentials.Count > 0)
    {
        Console.WriteLine(
            "Generated initial-user credentials (save them now; they are shown only when created):");
        foreach (var credential in credentials)
        {
            Console.WriteLine($"{credential.Email}: {credential.Password}");
        }
    }

    Console.ResetColor();
    return;
}

app.UseMiddleware<ExceptionMiddleware>();

if (IsCommand(args, "console"))
{
    await backend.ConsoleApp.ConsoleApplication.RunAsync(app.Services);
    return;
}

if (args.Length > 0 &&
    args[0].Equals("reset-password", StringComparison.OrdinalIgnoreCase))
{
    if (args.Length != 2 || string.IsNullOrWhiteSpace(args[1]))
    {
        Console.Error.WriteLine("Usage: reset-password <email-address>");
        Environment.ExitCode = 1;
        return;
    }

    await PasswordResetUtility.ResetPasswordAsync(app.Services, args[1]);
    return;
}

if (app.Environment.IsDevelopment())
{
    app.UseSwaggerConfiguration();
}

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseCors(
    app.Environment.IsDevelopment()
        ? CorsConfiguration.DevelopmentPolicy
        : CorsConfiguration.ProductionPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();

static bool IsCommand(string[] args, string command) =>
    args.Length == 1 &&
    args[0].Equals(command, StringComparison.OrdinalIgnoreCase);

public partial class Program
{
}
