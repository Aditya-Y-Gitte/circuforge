using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using backend.Controllers;
using backend.Data;
using backend.Data.Seed;
using backend.DTOs.Industry;
using backend.Models.Identity;
using backend.Models.Industries;
using backend.Modules.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace Circuforge.Backend.Tests;

public sealed class AuthorizationPipelineTests
    : IClassFixture<CircuforgeApplicationFactory>
{
    private readonly CircuforgeApplicationFactory _factory;

    public AuthorizationPipelineTests(CircuforgeApplicationFactory factory) =>
        _factory = factory;

    [Fact]
    public async Task AnonymousGovernmentEndpointReturnsUnauthorized() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient()
            .GetAsync("/api/government/dashboard")).StatusCode);

    [Fact]
    public async Task AnonymousAdminEndpointReturnsUnauthorized() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient()
            .GetAsync("/api/v1/admin/sectors")).StatusCode);

    [Fact]
    public async Task AnonymousOrganizationEndpointReturnsUnauthorized() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _factory.CreateClient()
            .GetAsync("/api/industry/plants")).StatusCode);

    [Fact]
    public async Task PublicHealthEndpointRemainsAccessible() =>
        Assert.Equal(HttpStatusCode.OK, (await _factory.CreateClient()
            .GetAsync("/api/health")).StatusCode);

    [Fact]
    public async Task PublicLoginEndpointIsNotChallenged()
    {
        var response = await _factory.CreateClient().PostAsync(
            "/api/auth/login",
            new StringContent("{}", Encoding.UTF8, "application/json"));

        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AnonymousUserCannotIssueAdministrativePasswordReset()
    {
        var response = await _factory.CreateClient().PostAsync(
            $"/api/auth/admin/password-reset/{Guid.NewGuid()}",
            content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task OrganizationMemberCannotIssueAdministrativePasswordReset()
    {
        var response = await CreateRoleClient(AuthRoles.OrganizationMember)
            .PostAsync(
                $"/api/auth/admin/password-reset/{Guid.NewGuid()}",
                content: null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public void AuthenticationEndpointsHaveRecoveryAndAbuseRateLimits()
    {
        AssertRateLimit<AuthController>(
            nameof(AuthController.LoginAsync),
            "AuthenticationLogin");
        AssertRateLimit<AuthController>(
            nameof(AuthController.RefreshAsync),
            "AuthenticationRefresh");
        AssertRateLimit<AuthController>(
            nameof(AuthController.ForgotPasswordAsync),
            "AuthenticationRecovery");
        AssertRateLimit<AuthController>(
            nameof(AuthController.ResetPasswordAsync),
            "AuthenticationRecovery");
        AssertRateLimit<AuthController>(
            nameof(AuthController.IssueAdministrativePasswordResetAsync),
            "AdministrativePasswordReset");
    }

    private static void AssertRateLimit<TController>(
        string methodName,
        string policyName)
    {
        var method = typeof(TController).GetMethod(methodName);
        Assert.NotNull(method);
        var attribute = method!.GetCustomAttributes(
            typeof(EnableRateLimitingAttribute),
            inherit: true)
            .Cast<EnableRateLimitingAttribute>()
            .Single();
        Assert.Equal(policyName, attribute.PolicyName);
    }

    [Fact]
    public async Task OrganizationAdministratorCannotAccessGovernmentDashboard()
    {
        var response = await CreateRoleClient(AuthRoles.OrganizationAdmin)
            .GetAsync("/api/government/dashboard");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GovernmentOfficerCannotManageSectors()
    {
        var response = await CreateRoleClient(AuthRoles.GovernmentOfficer)
            .GetAsync("/api/v1/admin/sectors");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GovernmentSuperAdministratorCanManageSectors()
    {
        var response = await CreateRoleClient(AuthRoles.GovernmentSuperAdmin)
            .GetAsync("/api/v1/admin/sectors");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task OrganizationMemberCannotAccessGovernmentDashboard()
    {
        var response = await CreateRoleClient(AuthRoles.OrganizationMember)
            .GetAsync("/api/government/dashboard");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GovernmentOfficerCanAccessGovernmentDashboard()
    {
        var response = await CreateRoleClient(AuthRoles.GovernmentOfficer)
            .GetAsync("/api/government/dashboard");

        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task OrganizationMemberCannotAccessAdministratorProfile()
    {
        var response = await CreateRoleClient(AuthRoles.OrganizationMember)
            .GetAsync("/api/industry/profile");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task OrganizationMemberCannotVerifyTransactionPayments()
    {
        var response = await CreateRoleClient(
                AuthRoles.OrganizationMember,
                Guid.NewGuid())
            .PatchAsJsonAsync(
                $"/api/transactions/{Guid.NewGuid()}/payments/{Guid.NewGuid()}/status",
                new { status = "Paid" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task OrganizationPlantListIsScopedToClaimedOrganization()
    {
        var organizationA = Guid.NewGuid();
        var organizationB = Guid.NewGuid();
        await _factory.SeedOrganizationsAsync(organizationA, organizationB);

        var client = CreateRoleClient(
            AuthRoles.OrganizationMember,
            organizationA);
        var response = await client.GetAsync("/api/industry/plants");
        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Organization A Plant", content);
        Assert.DoesNotContain("Organization B Plant", content);
    }

    private HttpClient CreateRoleClient(string role, Guid? organizationId = null)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.RoleHeader, role);
        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.UserIdHeader,
            Guid.NewGuid().ToString());

        if (organizationId.HasValue)
        {
            client.DefaultRequestHeaders.Add(
                TestAuthenticationHandler.OrganizationHeader,
                organizationId.Value.ToString());
        }

        return client;
    }
}

public sealed class IdentitySeederTests
{
    [Fact]
    public async Task SeedingIsIdempotentAndDoesNotReactivateLegacyRoles()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        var services = new ServiceCollection();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(databaseName));
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

        using var provider = services.BuildServiceProvider();
        await IdentitySeeder.SeedAsync(provider);

        using (var changeScope = provider.CreateScope())
        {
            var db = changeScope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();
            var legacyRole = await db.Roles.SingleAsync(role =>
                role.Name == AuthRoles.ComplianceOfficer);
            legacyRole.IsActive = false;
            legacyRole.Description = "Preserved administrator decision.";
            await db.SaveChangesAsync();
        }

        await IdentitySeeder.SeedAsync(provider);

        using var verificationScope = provider.CreateScope();
        var verificationDb = verificationScope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
        var roles = await verificationDb.Roles.ToListAsync();
        var assignments = await verificationDb.UserRoles.ToListAsync();

        Assert.Equal(10, roles.Count);
        Assert.Equal(
            assignments.Count,
            assignments.Select(assignment => new
            {
                assignment.UserId,
                assignment.RoleId
            }).Distinct().Count());
        Assert.False(roles.Single(role =>
            role.Name == AuthRoles.ComplianceOfficer).IsActive);
        Assert.Equal(
            "Preserved administrator decision.",
            roles.Single(role => role.Name == AuthRoles.ComplianceOfficer)
                .Description);
    }
}

public sealed class RegistrationScopeTests
    : IClassFixture<CircuforgeApplicationFactory>
{
    private readonly CircuforgeApplicationFactory _factory;

    public RegistrationScopeTests(CircuforgeApplicationFactory factory) =>
        _factory = factory;

    [Fact]
    public async Task RegistrationRejectsNonPhaseOneSector()
    {
        var sectorId = await _factory.GetOrCreateSectorAsync("Steel");
        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations",
            CreateRegistrationRequest(sectorId, "Steel"));

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("only for Paper and Sugar", content);
    }

    [Fact]
    public async Task RegistrationAcceptsPaperSector()
    {
        var sectorId = await _factory.GetOrCreateSectorAsync("Paper");
        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations",
            CreateRegistrationRequest(sectorId, "Paper"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task RegistrationAcceptsSugarSector()
    {
        var sectorId = await _factory.GetOrCreateSectorAsync("Sugar");
        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/registrations",
            CreateRegistrationRequest(sectorId, "Sugar"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static RegisterIndustryRequestDTO CreateRegistrationRequest(
        Guid sectorId,
        string suffix) =>
        new()
        {
            CompanyName = $"{suffix} Registration {Guid.NewGuid():N}",
            GSTIN = TestRegistrationIdentityData.CreateGstin(),
            CIN = TestRegistrationIdentityData.CreateCin(),
            Email = $"{Guid.NewGuid():N}@example.test",
            Phone = "1000000000",
            RegisteredAddress = "Registration address",
            SectorId = sectorId,
            FoundedYear = 2020,
            EmployeeCount = 25,
            PlantName = $"{suffix} Plant",
            PlantCode = $"PLANT-{Guid.NewGuid():N}",
            PlantType = "Manufacturing",
            PlantAddress = "Plant address",
            AnnualCapacity = 100,
            PlantEmployeeCount = 10,
            ContactName = "Registration Contact",
            ContactEmail = $"contact-{Guid.NewGuid():N}@example.test",
            ContactPhone = "1000000001",
            Designation = "Manager",
            Password = RegistrationRequestData.Password,
            ConfirmPassword = RegistrationRequestData.Password
        };
}

public sealed class CircuforgeApplicationFactory : WebApplicationFactory<Program>
{
    private const string TestSigningKey =
        "test-signing-key-with-at-least-thirty-two-characters";
    private const string TestConnectionString =
        "Host=127.0.0.1;Port=1;Database=circuforge_tests;Username=test;Password=test";
    private readonly string _databaseName = Guid.NewGuid().ToString("N");
    private readonly string? _previousSigningKey;
    private readonly string? _previousConnectionString;
    private readonly string? _previousCorsOrigin;
    private readonly string? _previousStorageRoot;

    public CircuforgeApplicationFactory()
    {
        // The minimal-host bootstrap reads environment configuration before
        // WebApplicationFactory applies ConfigureAppConfiguration.
        _previousSigningKey = Environment.GetEnvironmentVariable("Jwt__SigningKey");
        _previousConnectionString = Environment.GetEnvironmentVariable(
            "ConnectionStrings__PostgresConnection");
        _previousCorsOrigin = Environment.GetEnvironmentVariable(
            "Cors__AllowedOrigins__0");
        _previousStorageRoot = Environment.GetEnvironmentVariable(
            "FileStorage__RootPath");
        Environment.SetEnvironmentVariable("Jwt__SigningKey", TestSigningKey);
        Environment.SetEnvironmentVariable(
            "ConnectionStrings__PostgresConnection",
            TestConnectionString);
        Environment.SetEnvironmentVariable(
            "Cors__AllowedOrigins__0",
            "https://frontend.example.test");
        Environment.SetEnvironmentVariable(
            "FileStorage__RootPath",
            Path.Combine(Path.GetTempPath(), "circuforge-tests", "uploads"));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Environment.SetEnvironmentVariable("Jwt__SigningKey", _previousSigningKey);
            Environment.SetEnvironmentVariable(
                "ConnectionStrings__PostgresConnection",
                _previousConnectionString);
            Environment.SetEnvironmentVariable(
                "Cors__AllowedOrigins__0",
                _previousCorsOrigin);
            Environment.SetEnvironmentVariable(
                "FileStorage__RootPath",
                _previousStorageRoot);
        }

        base.Dispose(disposing);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName)
                    .ConfigureWarnings(warnings => warnings.Ignore(
                        InMemoryEventId.TransactionIgnoredWarning)));

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthenticationHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthenticationHandler.SchemeName;
                options.DefaultForbidScheme = TestAuthenticationHandler.SchemeName;
            }).AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                TestAuthenticationHandler.SchemeName,
                _ => { });
        });
    }

    public async Task SeedOrganizationsAsync(Guid organizationA, Guid organizationB)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (await db.Industries.AnyAsync(x => x.Id == organizationA))
        {
            return;
        }

        var sectorId = Guid.NewGuid();
        db.Sectors.Add(new backend.Models.Masters.Sector
        {
            Id = sectorId,
            Name = "Paper",
            CreatedAt = DateTime.UtcNow
        });

        db.Industries.AddRange(
            Organization(organizationA, sectorId, "A"),
            Organization(organizationB, sectorId, "B"));
        db.Plants.AddRange(
            Plant(organizationA, "Organization A Plant", "A-PLANT"),
            Plant(organizationB, "Organization B Plant", "B-PLANT"));
        await db.SaveChangesAsync();
    }

    public async Task<Guid> GetOrCreateSectorAsync(string name)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var existing = await db.Sectors.SingleOrDefaultAsync(sector =>
            sector.Name == name && !sector.IsDeleted);

        if (existing is not null)
        {
            return existing.Id;
        }

        var sector = new backend.Models.Masters.Sector
        {
            Id = Guid.NewGuid(),
            Name = name,
            CreatedAt = DateTime.UtcNow
        };
        db.Sectors.Add(sector);
        await db.SaveChangesAsync();
        return sector.Id;
    }

    public async Task EnsureOrganizationAdminRoleAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (await db.Roles.AnyAsync(role => role.Name == AuthRoles.OrganizationAdmin))
        {
            return;
        }

        db.Roles.Add(new backend.Models.Identity.Role
        {
            Id = Guid.NewGuid(),
            Name = AuthRoles.OrganizationAdmin,
            DisplayName = "Organization Administrator",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }

    private static Industry Organization(Guid id, Guid sectorId, string suffix) => new()
    {
        Id = id,
        CompanyName = $"Organization {suffix}",
        RegistrationId = $"ORG-{suffix}",
        GSTIN = $"GSTIN-{suffix}",
        CIN = $"CIN-{suffix}",
        Email = $"{suffix.ToLowerInvariant()}@example.test",
        Phone = "1000000000",
        RegisteredAddress = $"{suffix} Address",
        FoundedYear = 2020,
        Status = "Active",
        SectorId = sectorId,
        CreatedAt = DateTime.UtcNow
    };

    private static Plant Plant(Guid industryId, string name, string code) => new()
    {
        Id = Guid.NewGuid(),
        IndustryId = industryId,
        Name = name,
        PlantCode = code,
        PlantType = "Mill",
        Address = name,
        AnnualCapacity = 1,
        Status = "Active",
        CreatedAt = DateTime.UtcNow
    };
}

public sealed class TestAuthenticationHandler
    : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "Test";
    public const string RoleHeader = "X-Test-Role";
    public const string OrganizationHeader = "X-Test-Organization";
    public const string UserIdHeader = "X-Test-User-Id";

    public TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(RoleHeader, out var role) ||
            string.IsNullOrWhiteSpace(role))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var userId = Request.Headers.TryGetValue(UserIdHeader, out var userIdValue) &&
            Guid.TryParse(userIdValue.ToString(), out var parsedUserId)
            ? parsedUserId
            : Guid.NewGuid();
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Role, role.ToString())
        };

        if (Request.Headers.TryGetValue(OrganizationHeader, out var organizationId))
        {
            claims.Add(new Claim(
                ClaimNames.OrganizationId,
                organizationId.ToString()));
        }

        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(claims, SchemeName));
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(principal, SchemeName)));
    }
}
