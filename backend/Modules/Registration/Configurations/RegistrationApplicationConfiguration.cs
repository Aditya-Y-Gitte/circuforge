using backend.Models.Registration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace backend.Data.Configurations.Registration;

public sealed class RegistrationApplicationConfiguration
    : IEntityTypeConfiguration<RegistrationApplication>
{
    public void Configure(EntityTypeBuilder<RegistrationApplication> builder)
    {
        builder.HasIndex(application => application.ApplicationReference).IsUnique();
        builder.HasIndex(application => application.TrackingSecretHash).IsUnique();
        builder.HasIndex(application => new { application.Status, application.SectorId });
        builder.HasIndex(application => application.GSTIN);
        builder.HasIndex(application => application.CIN);
        builder.HasIndex(application => application.ApprovedIndustryId).IsUnique();

        builder.Property(application => application.ApplicationReference)
            .HasMaxLength(64)
            .IsRequired();
        builder.Property(application => application.TrackingSecretHash)
            .HasMaxLength(64)
            .IsRequired();
        builder.Property(application => application.ApplicantPasswordHash)
            .HasMaxLength(512);
        builder.Property(application => application.Status)
            .HasMaxLength(50)
            .IsConcurrencyToken()
            .IsRequired();
        builder.Property(application => application.CompanyName)
            .HasMaxLength(200)
            .IsRequired();
        builder.Property(application => application.GSTIN)
            .HasMaxLength(64)
            .IsRequired();
        builder.Property(application => application.CIN)
            .HasMaxLength(64)
            .IsRequired();
        builder.Property(application => application.Email)
            .HasMaxLength(320)
            .IsRequired();
        builder.Property(application => application.Phone)
            .HasMaxLength(30)
            .IsRequired();
        builder.Property(application => application.Website).HasMaxLength(2048);
        builder.Property(application => application.RegisteredAddress)
            .HasMaxLength(1000)
            .IsRequired();
        builder.Property(application => application.PrimaryPlantName)
            .HasMaxLength(200)
            .IsRequired();
        builder.Property(application => application.PrimaryPlantCode)
            .HasMaxLength(100)
            .IsRequired();
        builder.Property(application => application.PrimaryPlantType)
            .HasMaxLength(100)
            .IsRequired();
        builder.Property(application => application.PrimaryPlantAddress)
            .HasMaxLength(1000)
            .IsRequired();
        builder.Property(application => application.PrimaryPlantAnnualCapacity)
            .HasPrecision(18, 2);
        builder.Property(application => application.PrimaryPlantLatitude)
            .HasPrecision(10, 7);
        builder.Property(application => application.PrimaryPlantLongitude)
            .HasPrecision(10, 7);
        builder.Property(application => application.PrimaryContactName)
            .HasMaxLength(200)
            .IsRequired();
        builder.Property(application => application.PrimaryContactDesignation)
            .HasMaxLength(150)
            .IsRequired();
        builder.Property(application => application.PrimaryContactEmail)
            .HasMaxLength(320)
            .IsRequired();
        builder.Property(application => application.PrimaryContactPhone)
            .HasMaxLength(30)
            .IsRequired();

        builder.HasOne(application => application.Sector)
            .WithMany()
            .HasForeignKey(application => application.SectorId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(application => application.ApprovedIndustry)
            .WithMany()
            .HasForeignKey(application => application.ApprovedIndustryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
