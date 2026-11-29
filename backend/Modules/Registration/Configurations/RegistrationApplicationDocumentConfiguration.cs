using backend.Models.Registration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace backend.Data.Configurations.Registration;

public sealed class RegistrationApplicationDocumentConfiguration
    : IEntityTypeConfiguration<RegistrationApplicationDocument>
{
    public void Configure(EntityTypeBuilder<RegistrationApplicationDocument> builder)
    {
        builder.HasIndex(document => new
        {
            document.RegistrationApplicationId,
            document.Status
        });
        builder.HasIndex(document => document.ReplacesDocumentId);
        builder.Property(document => document.DocumentName).HasMaxLength(200).IsRequired();
        builder.Property(document => document.DocumentType).HasMaxLength(100).IsRequired();
        builder.Property(document => document.StorageKey).HasMaxLength(1024).IsRequired();
        builder.Property(document => document.OriginalFileName).HasMaxLength(255).IsRequired();
        builder.Property(document => document.ContentType).HasMaxLength(255).IsRequired();
        builder.Property(document => document.Status).HasMaxLength(50).IsRequired();
        builder.Property(document => document.ApplicantVisibleRemarks).HasMaxLength(4000);

        builder.HasOne(document => document.RegistrationApplication)
            .WithMany(application => application.Documents)
            .HasForeignKey(document => document.RegistrationApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(document => document.ReviewedByUser)
            .WithMany()
            .HasForeignKey(document => document.ReviewedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(document => document.ReplacesDocument)
            .WithMany(document => document.Replacements)
            .HasForeignKey(document => document.ReplacesDocumentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
