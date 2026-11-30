using backend.Configuration;
using backend.Data;
using backend.Middleware;
using backend.Services.Admin;
using backend.Services.Audit;
using backend.Services.Analytics;
using backend.Services.Compliance;
using backend.Services.Exchange;
using backend.Services.Government;
using backend.Services.Industries;
using backend.Services.Marketplace;
using backend.Services.Reports;
using backend.Services.Masters;
using backend.Modules.Registration.Services;
using backend.Services.Storage;
using backend.Services.Transactions;
using backend.Services.Waste;
using backend.Services.Infrastructure;
using backend.Services.Roles;
using backend.Services.Users;
using backend.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;

using backend.Data.Seed;

using backend.Models.Identity;
using Microsoft.AspNetCore.Identity;
using System.Threading.RateLimiting;
using backend.Services.Auth;

var builder = WebApplication.CreateBuilder(args);

const string DevelopmentCorsPolicy = "DevelopmentCors";
const string ProductionCorsPolicy = "ProductionCors";

// =========================================================
// Database configuration
// =========================================================

var postgresConnectionString =
    builder.Configuration.GetConnectionString(
        "PostgresConnection");

if (string.IsNullOrWhiteSpace(postgresConnectionString))
{
    throw new InvalidOperationException(
        "The PostgreSQL connection string is not configured. " +
        "For local development, set the User Secret " +
        "'ConnectionStrings:PostgresConnection'.");
}

if (
    args.Length == 1 &&
    args[0].Equals(
        "seed-mock-data",
        StringComparison.OrdinalIgnoreCase)
)
{
    var options = new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseNpgsql(postgresConnectionString)
        .Options;

    await using var dbContext =
        new ApplicationDbContext(options);

    var credentials = await MockDataSeeder.SeedAsync(dbContext);

    Console.WriteLine(
        "Circuforge demo data and accounts were seeded successfully.");
    Console.WriteLine(
        "Generated demo credentials (save them now; they are shown only for this run):");
    foreach (var credential in credentials)
    {
        Console.WriteLine(
            $"{credential.Email}: {credential.Password}");
    }

    return;
}

builder.Services.AddDbContext<ApplicationDbContext>(
    options =>
    {
        options.UseNpgsql(postgresConnectionString);
    });

// =========================================================
// Controllers
// =========================================================

builder.Services.AddControllers();

// Tracking credentials are accepted by an anonymous endpoint. Partition by
// remote address and do not queue excess requests so secret guessing cannot
// consume server capacity.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(
        "AuthenticationLogin",
        httpContext => RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy(
        "AuthenticationRecovery",
        httpContext => RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy(
        "AuthenticationRefresh",
        httpContext => RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy(
        "AdministrativePasswordReset",
        httpContext => RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy(
        "RegistrationSubmission",
        httpContext => RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 100,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy(
        "RegistrationTracking",
        httpContext => RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

// =========================================================
// Authentication and authorization
// =========================================================
//
// AddAuthenticationServices registers:
//
// - JWT Bearer authentication
// - JWT configuration and validation
// - IAuthService
// - IJwtService
// - IPasswordPolicyService
// - IPasswordHasher<User>
// - ICurrentUserService
// - IDateTimeProvider
// - IHttpContextAccessor
//
// Do not register those dependencies again below.
//

builder.Services.AddScoped<
    IPasswordHasher<User>,
    PasswordHasher<User>>();

builder.Services.AddAuthenticationServices(
    builder.Configuration,
    builder.Environment);

// =========================================================
// Admin services
// =========================================================

builder.Services.AddScoped<
    IIndustryApprovalService,
    IndustryApprovalService>();

// =========================================================
// Government services
// =========================================================

builder.Services.AddScoped<
    IGovernmentAccessGuard,
    GovernmentAccessGuard>();

builder.Services.AddScoped<
    IGovernmentDashboardService,
    GovernmentDashboardService>();

builder.Services.AddScoped<
    IIndustryRegistryService,
    IndustryRegistryService>();

builder.Services.AddScoped<
    IWasteMonitoringService,
    WasteMonitoringService>();

builder.Services.AddScoped<
    IComplianceService,
    ComplianceService>();

builder.Services.AddScoped<
    IReportsService,
    ReportsService>();

builder.Services.AddScoped<
    IRegistrationApplicationReviewService,
    RegistrationApplicationReviewService>();

builder.Services.AddScoped<
    IRegistrationApplicationDocumentService,
    RegistrationApplicationDocumentService>();

builder.Services.AddScoped<
    IRegistrationApplicationResubmissionService,
    RegistrationApplicationResubmissionService>();

// Government Notification Center.
// Fully qualified names avoid conflicts with the shared
// current-user notification service.
builder.Services.AddScoped<
    backend.Services.Government.INotificationService,
    backend.Services.Government.NotificationService>();

// =========================================================
// Industry profile and plant services
// =========================================================

builder.Services.AddScoped<
    IIndustryService,
    IndustryService>();

builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<
    ICurrentUserService,
    CurrentUserService>();

builder.Services.AddScoped<
    IUnitService,
    UnitService>();

builder.Services.AddSingleton<
    IDateTimeProvider,
    DateTimeProvider>();

builder.Services.AddScoped<
    IPlantService,
    PlantService>();

builder.Services.AddScoped<
    IIndustryRegistrationService,
    IndustryRegistrationService>();

builder.Services.AddScoped<
    IRegistrationApplicationActivationService,
    RegistrationApplicationActivationService>();

builder.Services.AddScoped<
    IRegistrationGovernmentNotificationService,
    RegistrationGovernmentNotificationService>();

builder.Services.AddScoped<
    IFacilityVerificationService,
    FacilityVerificationService>();

builder.Services.AddScoped<
    IIndustryDocumentService,
    IndustryDocumentService>();

builder.Services.AddScoped<
    ISectorService,
    SectorService>();

builder.Services.AddScoped<
    IAuditService,
    AuditService>();

builder.Services.AddScoped<
    IUserService,
    UserService>();

builder.Services.AddScoped<
    IRoleService,
    RoleService>();

builder.Services.AddScoped<
    IWasteCategoryService,
    WasteCategoryService>();

builder.Services.AddScoped<
    IWasteTypeService,
    WasteTypeService>();

// =========================================================
// Waste and marketplace services
// =========================================================

builder.Services.AddScoped<
    IWasteInventoryService,
    WasteInventoryService>();

builder.Services.AddScoped<
    IMaterialPassportService,
    MaterialPassportService>();

builder.Services.AddScoped<
    IWasteCertificateService,
    WasteCertificateService>();

builder.Services.AddScoped<
    IMarketplaceListingService,
    MarketplaceListingService>();

builder.Services.AddScoped<
    IMarketplaceInquiryService,
    MarketplaceInquiryService>();

builder.Services.AddScoped<
    IFavoriteListingService,
    FavoriteListingService>();

// =========================================================
// Exchange and transaction services
// =========================================================

builder.Services.AddScoped<
    IExchangeMatchService,
    ExchangeMatchService>();

builder.Services.AddScoped<
    IExchangeProposalService,
    ExchangeProposalService>();

builder.Services.AddScoped<
    IExchangeAgreementService,
    ExchangeAgreementService>();

builder.Services.AddScoped<
    ITransactionService,
    TransactionService>();

builder.Services.AddScoped<
    ITransactionDocumentService,
    TransactionDocumentService>();

// =========================================================
// Industry compliance services
// =========================================================

builder.Services.AddScoped<
    IComplianceCertificateService,
    ComplianceCertificateService>();

builder.Services.AddScoped<
    IComplianceSubmissionService,
    ComplianceSubmissionService>();

builder.Services.AddScoped<
    ICorrectiveActionService,
    CorrectiveActionService>();

// =========================================================
// Analytics and reports
// =========================================================

builder.Services.AddScoped<
    IIndustryAnalyticsService,
    IndustryAnalyticsService>();

builder.Services.AddScoped<
    IIndustryReportService,
    IndustryReportService>();

// =========================================================
// File storage
// =========================================================

builder.Services
    .AddOptions<FileStorageOptions>()
    .Bind(builder.Configuration.GetSection(
        FileStorageOptions.SectionName))
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.RootPath),
        "FileStorage:RootPath must be configured.")
    .Validate(
        options => options.MaximumFileSizeBytes > 0,
        "FileStorage:MaximumFileSizeBytes must be greater than zero.")
    .Validate(
        options => options.AllowedExtensions is { Length: > 0 },
        "FileStorage:AllowedExtensions must contain at least one extension.")
    .Validate(
        options => builder.Environment.IsDevelopment() ||
                   Path.IsPathFullyQualified(options.RootPath),
        "Production FileStorage:RootPath must be an absolute path to a durable shared volume.")
    .ValidateOnStart();

builder.Services.AddScoped<
    IFileStorageService,
    LocalFileStorageService>();

// =========================================================
// Shared/current-user notifications
// =========================================================

builder.Services.AddScoped<
    backend.Services.Notifications.INotificationService,
    backend.Services.Notifications.NotificationService>();

// =========================================================
// OpenAPI and Swagger
// =========================================================

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen();

// =========================================================
// Health checks
// =========================================================

builder.Services
    .AddHealthChecks()
    .AddCheck<PostgresHealthCheck>("postgresql")
    .AddCheck<FileStorageHealthCheck>("file-storage");

// =========================================================
// CORS
// =========================================================
//
// This permissive policy is for local development only.
// Production must allow only known frontend origins.
//

var corsOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddCors(options =>
        options.AddPolicy(
            DevelopmentCorsPolicy,
            policy => policy
                .AllowAnyOrigin()
                .AllowAnyHeader()
                .AllowAnyMethod()));
}
else
{
    var normalizedOrigins = corsOrigins
        .Where(origin => !string.IsNullOrWhiteSpace(origin))
        .Select(origin => origin.Trim().TrimEnd('/'))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray();

    if (normalizedOrigins.Length == 0 ||
        normalizedOrigins.Any(origin =>
            !Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(uri.UserInfo) ||
            uri.AbsolutePath != "/" ||
            !string.IsNullOrEmpty(uri.Query) ||
            !string.IsNullOrEmpty(uri.Fragment)))
    {
        throw new InvalidOperationException(
            "Production CORS requires one or more valid HTTPS origins in Cors:AllowedOrigins.");
    }

    builder.Services.AddCors(options =>
        options.AddPolicy(
            ProductionCorsPolicy,
            policy => policy
                .WithOrigins(normalizedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()));
}

var forwardedProxyAddresses = builder.Configuration
    .GetSection("ForwardedHeaders:KnownProxies")
    .Get<string[]>() ?? Array.Empty<string>();
var knownProxies = new List<IPAddress>();
foreach (var proxyAddress in forwardedProxyAddresses)
{
    if (!IPAddress.TryParse(proxyAddress, out var address))
    {
        throw new InvalidOperationException(
            "ForwardedHeaders:KnownProxies must contain valid IP addresses.");
    }

    knownProxies.Add(address);
}

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    foreach (var address in knownProxies)
    {
        options.KnownProxies.Add(address);
    }
});

var app = builder.Build();

// =========================================================
// Identity seed command
//
// Usage:
// dotnet run -- seed-identity
// =========================================================

if (
    args.Length == 1 &&
    args[0].Equals(
        "seed-identity",
        StringComparison.OrdinalIgnoreCase)
)
{
    var credentials = await IdentitySeeder.SeedAsync(
        app.Services);

    Console.ForegroundColor =
        ConsoleColor.Green;

    Console.WriteLine(
        "Roles and initial platform users " +
        "were seeded successfully.");
    if (credentials.Count > 0)
    {
        Console.WriteLine(
            "Generated initial-user credentials (save them now; they are shown only when created):");
        foreach (var credential in credentials)
        {
            Console.WriteLine(
                $"{credential.Email}: {credential.Password}");
        }
    }

    Console.ResetColor();

    return;
}

// =========================================================
// Global exception handling
// =========================================================

app.UseMiddleware<ExceptionMiddleware>();

if (args.Length == 1 &&
    args[0].Equals(
        "console",
        StringComparison.OrdinalIgnoreCase))
{
    await backend.ConsoleApp.ConsoleApplication
        .RunAsync(app.Services);

    return;
}

// =========================================================
// Administrative command handling
// =========================================================
//
// Usage from the solution root:
//
// dotnet run --project .\backend\backend.csproj --
//     reset-password admin@circuforge.com
//

if (args.Length > 0 &&
    args[0].Equals(
        "reset-password",
        StringComparison.OrdinalIgnoreCase))
{
    if (args.Length != 2 ||
        string.IsNullOrWhiteSpace(args[1]))
    {
        Console.Error.WriteLine(
            "Usage: reset-password <email-address>");

        Environment.ExitCode = 1;
        return;
    }

    await PasswordResetUtility.ResetPasswordAsync(
        app.Services,
        args[1]);

    return;
}

// =========================================================
// Swagger
// =========================================================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI(
        options =>
        {
            options.SwaggerEndpoint(
                "/swagger/v1/swagger.json",
                "Circuforge API v1");

            // Swagger is served at the application root.
            options.RoutePrefix = string.Empty;
            options.DocumentTitle = "Circuforge API";
        });
}

// =========================================================
// HTTP middleware pipeline
// =========================================================

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseCors(
    app.Environment.IsDevelopment()
        ? DevelopmentCorsPolicy
        : ProductionCorsPolicy);

app.UseRateLimiter();

// Authentication must always execute before authorization.
app.UseAuthentication();
app.UseAuthorization();

// =========================================================
// Endpoints
// =========================================================

app.MapControllers();

app.MapHealthChecks("/health");

app.Run();

public partial class Program
{
}
