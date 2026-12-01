using backend.Enums;
using backend.Models.Audit;
using backend.Models.Compliance;
using backend.Models.Exchange;
using backend.Models.Identity;
using backend.Models.Industries;
using backend.Models.Marketplace;
using backend.Models.Masters;
using backend.Models.Notifications;
using backend.Models.Registration;
using backend.Models.Transactions;
using backend.Models.Waste;
using backend.Models.Government;


using Microsoft.EntityFrameworkCore;

namespace backend.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected override void ConfigureConventions(
        ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<TransactionStatus>()
            .HaveConversion<string>();

        configurationBuilder.Properties<ShipmentStatus>()
            .HaveConversion<string>();

        configurationBuilder.Properties<PaymentStatus>()
            .HaveConversion<string>();

        configurationBuilder.Properties<NotificationSeverity>()
            .HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("dev");

        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(ApplicationDbContext).Assembly);

        modelBuilder.Entity<ComplianceReview>()
            .HasOne(review => review.Reviewer)
            .WithMany()
            .HasForeignKey(review => review.ReviewerUserId);
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<UserRole> UserRoles => Set<UserRole>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Sector> Sectors => Set<Sector>();

    public DbSet<WasteCategory> WasteCategories => Set<WasteCategory>();

    public DbSet<WasteType> WasteTypes => Set<WasteType>();

    public DbSet<Unit> Units => Set<Unit>();

    public DbSet<Location> Locations => Set<Location>();

    public DbSet<Industry> Industries => Set<Industry>();

    public DbSet<Plant> Plants => Set<Plant>();

    public DbSet<ContactPerson> ContactPersons => Set<ContactPerson>();

    public DbSet<IndustryDocument> IndustryDocuments =>
        Set<IndustryDocument>();

    public DbSet<ESGProfile> ESGProfiles => Set<ESGProfile>();

    public DbSet<WasteInventory> WasteInventories =>
        Set<WasteInventory>();

    public DbSet<MaterialPassport> MaterialPassports =>
        Set<MaterialPassport>();

    public DbSet<WasteCertificate> WasteCertificates =>
        Set<WasteCertificate>();

    public DbSet<MarketplaceListing> MarketplaceListings =>
        Set<MarketplaceListing>();

    public DbSet<FavoriteListing> FavoriteListings =>
        Set<FavoriteListing>();

    public DbSet<MarketplaceInquiry> MarketplaceInquiries =>
        Set<MarketplaceInquiry>();

    public DbSet<MarketplaceView> MarketplaceViews =>
        Set<MarketplaceView>();

    public DbSet<ExchangeMatch> ExchangeMatches => Set<ExchangeMatch>();

    public DbSet<ExchangeProposal> ExchangeProposals =>
        Set<ExchangeProposal>();

    public DbSet<ExchangeAgreement> ExchangeAgreements =>
        Set<ExchangeAgreement>();

    public DbSet<Transaction> Transactions => Set<Transaction>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<Shipment> Shipments => Set<Shipment>();

    public DbSet<TransactionDocument> TransactionDocuments =>
        Set<TransactionDocument>();

    public DbSet<ComplianceCertificate> ComplianceCertificates =>
        Set<ComplianceCertificate>();

    public DbSet<ComplianceSubmission> ComplianceSubmissions =>
        Set<ComplianceSubmission>();

    public DbSet<ComplianceReview> ComplianceReviews =>
        Set<ComplianceReview>();

    public DbSet<CorrectiveAction> CorrectiveActions =>
        Set<CorrectiveAction>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<NotificationPreference> NotificationPreferences =>
        Set<NotificationPreference>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<ComplianceNotice> ComplianceNotices { get; set; }

    public DbSet<GeneratedReport> GeneratedReports { get; set; }

    /// <summary>
    /// Gets the password-reset tokens issued to users.
    /// </summary>
    public DbSet<PasswordResetToken> PasswordResetTokens =>
        Set<PasswordResetToken>();

    /// <summary>
    /// Gets pre-approval organization registration applications.
    /// </summary>
    public DbSet<RegistrationApplication> RegistrationApplications =>
        Set<RegistrationApplication>();

    public DbSet<RegistrationApplicationStatusHistory>
        RegistrationApplicationStatusHistory =>
        Set<RegistrationApplicationStatusHistory>();

    public DbSet<RegistrationInformationRequest>
        RegistrationInformationRequests =>
        Set<RegistrationInformationRequest>();

    public DbSet<RegistrationApplicationDocument>
        RegistrationApplicationDocuments =>
        Set<RegistrationApplicationDocument>();
}
