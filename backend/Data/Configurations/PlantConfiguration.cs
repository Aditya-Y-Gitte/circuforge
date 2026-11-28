using backend.Models.Industries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace backend.Data.Configurations;

public sealed class PlantConfiguration : IEntityTypeConfiguration<Plant>
{
    public void Configure(EntityTypeBuilder<Plant> builder)
    {
        builder.HasOne(plant => plant.Location)
            .WithMany()
            .HasForeignKey(plant => plant.LocationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
