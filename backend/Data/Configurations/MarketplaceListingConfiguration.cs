using backend.Models.Marketplace;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace backend.Data.Configurations;

public sealed class MarketplaceListingConfiguration
    : IEntityTypeConfiguration<MarketplaceListing>
{
    public void Configure(EntityTypeBuilder<MarketplaceListing> builder)
    {
        builder.HasIndex(listing => listing.ListingCode)
            .IsUnique();
        builder.Property(listing => listing.Version)
            .IsRowVersion();
    }
}
