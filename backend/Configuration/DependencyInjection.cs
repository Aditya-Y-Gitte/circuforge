using backend.Data;
using backend.HealthChecks;
using backend.Modules.Registration.Services;
using backend.Services.Admin;
using backend.Services.Analytics;
using backend.Services.Audit;
using backend.Services.Auth;
using backend.Services.Compliance;
using backend.Services.Exchange;
using backend.Services.Government;
using backend.Services.Industries;
using backend.Services.Infrastructure;
using backend.Services.Marketplace;
using backend.Services.Masters;
using backend.Services.Reports;
using backend.Services.Roles;
using backend.Services.Storage;
using backend.Services.Transactions;
using backend.Services.Users;
using backend.Services.Waste;
using Microsoft.EntityFrameworkCore;

namespace backend.Configuration;

public static class DependencyInjection
{
    public static IServiceCollection AddBackendServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment,
        string postgresConnectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentException.ThrowIfNullOrWhiteSpace(postgresConnectionString);

        services.AddDbContext<ApplicationDbContext>(
            options => options.UseNpgsql(postgresConnectionString));
        services.AddControllers();

        services.AddRateLimitingConfiguration();
        services.AddAuthenticationServices(configuration, environment);
        services.AddApplicationServices();
        services.AddFileStorageConfiguration(configuration, environment);
        services.AddCorsConfiguration(configuration, environment);
        services.AddForwardedHeadersConfiguration(configuration);

        services.AddEndpointsApiExplorer();
        services.AddApiVersioningConfiguration();
        services.AddSwaggerConfiguration();

        services
            .AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgresql")
            .AddCheck<FileStorageHealthCheck>("file-storage");

        return services;
    }

    private static IServiceCollection AddApplicationServices(
        this IServiceCollection services)
    {
        services.AddAdminServices();
        services.AddGovernmentServices();
        services.AddIndustryServices();
        services.AddWasteAndMarketplaceServices();
        services.AddExchangeAndTransactionServices();
        services.AddComplianceServices();
        services.AddAnalyticsServices();
        services.AddNotificationServices();

        return services;
    }

    private static IServiceCollection AddAdminServices(
        this IServiceCollection services)
    {
        services.AddScoped<IIndustryApprovalService, IndustryApprovalService>();
        return services;
    }

    private static IServiceCollection AddGovernmentServices(
        this IServiceCollection services)
    {
        services.AddScoped<IGovernmentAccessGuard, GovernmentAccessGuard>();
        services.AddScoped<IGovernmentDashboardService, GovernmentDashboardService>();
        services.AddScoped<IIndustryRegistryService, IndustryRegistryService>();
        services.AddScoped<IWasteMonitoringService, WasteMonitoringService>();
        services.AddScoped<IComplianceService, ComplianceService>();
        services.AddScoped<IReportsService, ReportsService>();
        services.AddScoped<
            IRegistrationApplicationReviewService,
            RegistrationApplicationReviewService>();
        services.AddScoped<
            IRegistrationApplicationDocumentService,
            RegistrationApplicationDocumentService>();
        services.AddScoped<
            IRegistrationApplicationResubmissionService,
            RegistrationApplicationResubmissionService>();
        services.AddScoped<
            backend.Services.Government.INotificationService,
            backend.Services.Government.NotificationService>();

        return services;
    }

    private static IServiceCollection AddIndustryServices(
        this IServiceCollection services)
    {
        services.AddScoped<IIndustryService, IndustryService>();
        services.AddScoped<IUnitService, UnitService>();
        services.AddScoped<IPlantService, PlantService>();
        services.AddScoped<IIndustryRegistrationService, IndustryRegistrationService>();
        services.AddScoped<
            IRegistrationApplicationActivationService,
            RegistrationApplicationActivationService>();
        services.AddScoped<
            IRegistrationGovernmentNotificationService,
            RegistrationGovernmentNotificationService>();
        services.AddScoped<IFacilityVerificationService, FacilityVerificationService>();
        services.AddScoped<IIndustryDocumentService, IndustryDocumentService>();
        services.AddScoped<ISectorService, SectorService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IRoleService, RoleService>();

        return services;
    }

    private static IServiceCollection AddWasteAndMarketplaceServices(
        this IServiceCollection services)
    {
        services.AddScoped<IWasteCategoryService, WasteCategoryService>();
        services.AddScoped<IWasteTypeService, WasteTypeService>();
        services.AddScoped<IWasteInventoryService, WasteInventoryService>();
        services.AddScoped<IMaterialPassportService, MaterialPassportService>();
        services.AddScoped<IWasteCertificateService, WasteCertificateService>();
        services.AddScoped<IMarketplaceListingService, MarketplaceListingService>();
        services.AddScoped<IMarketplaceInquiryService, MarketplaceInquiryService>();
        services.AddScoped<IFavoriteListingService, FavoriteListingService>();

        return services;
    }

    private static IServiceCollection AddExchangeAndTransactionServices(
        this IServiceCollection services)
    {
        services.AddScoped<IExchangeMatchService, ExchangeMatchService>();
        services.AddScoped<IExchangeProposalService, ExchangeProposalService>();
        services.AddScoped<IExchangeAgreementService, ExchangeAgreementService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<ITransactionDocumentService, TransactionDocumentService>();

        return services;
    }

    private static IServiceCollection AddComplianceServices(
        this IServiceCollection services)
    {
        services.AddScoped<IComplianceCertificateService, ComplianceCertificateService>();
        services.AddScoped<IComplianceSubmissionService, ComplianceSubmissionService>();
        services.AddScoped<ICorrectiveActionService, CorrectiveActionService>();
        return services;
    }

    private static IServiceCollection AddAnalyticsServices(
        this IServiceCollection services)
    {
        services.AddScoped<IIndustryAnalyticsService, IndustryAnalyticsService>();
        services.AddScoped<IIndustryReportService, IndustryReportService>();
        return services;
    }

    private static IServiceCollection AddNotificationServices(
        this IServiceCollection services)
    {
        services.AddScoped<
            backend.Services.Notifications.INotificationService,
            backend.Services.Notifications.NotificationService>();
        return services;
    }
}
