using backend.Models.Registration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace backend.Data.Configurations.Registration;

public sealed class RegistrationInformationRequestConfiguration
    : IEntityTypeConfiguration<RegistrationInformationRequest>
{
    public void Configure(
        EntityTypeBuilder<RegistrationInformationRequest> builder)
    {
        builder.HasIndex(request => new
        {
            request.RegistrationApplicationId,
            request.Status
        });

        builder.Property(request => request.RequestDetails)
            .HasMaxLength(4000)
            .IsRequired();
        builder.Property(request => request.Status)
            .HasMaxLength(50)
            .IsRequired();
        builder.Property(request => request.ApplicantResponse).HasMaxLength(10000);

        builder.HasOne(request => request.RegistrationApplication)
            .WithMany(application => application.InformationRequests)
            .HasForeignKey(request => request.RegistrationApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(request => request.RequestedByUser)
            .WithMany()
            .HasForeignKey(request => request.RequestedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
