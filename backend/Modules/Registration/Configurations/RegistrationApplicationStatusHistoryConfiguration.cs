using backend.Models.Registration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace backend.Data.Configurations.Registration;

public sealed class RegistrationApplicationStatusHistoryConfiguration
    : IEntityTypeConfiguration<RegistrationApplicationStatusHistory>
{
    public void Configure(
        EntityTypeBuilder<RegistrationApplicationStatusHistory> builder)
    {
        builder.HasIndex(history => new
        {
            history.RegistrationApplicationId,
            history.CreatedAt
        });

        builder.Property(history => history.PreviousStatus).HasMaxLength(50);
        builder.Property(history => history.NewStatus)
            .HasMaxLength(50)
            .IsRequired();
        builder.Property(history => history.ApplicantVisibleRemarks).HasMaxLength(4000);

        builder.HasOne(history => history.RegistrationApplication)
            .WithMany(application => application.StatusHistory)
            .HasForeignKey(history => history.RegistrationApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(history => history.ChangedByUser)
            .WithMany()
            .HasForeignKey(history => history.ChangedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
