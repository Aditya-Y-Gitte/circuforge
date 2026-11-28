using backend.Models.Waste;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace backend.Data.Configurations;

public sealed class WasteInventoryConfiguration
    : IEntityTypeConfiguration<WasteInventory>
{
    public void Configure(EntityTypeBuilder<WasteInventory> builder)
    {
        builder.HasIndex(inventory => inventory.InventoryCode)
            .IsUnique();
        builder.Property(inventory => inventory.Version)
            .IsRowVersion();
    }
}
