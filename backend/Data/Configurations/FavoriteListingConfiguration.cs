using backend.Models.Marketplace;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace backend.Data.Configurations;

public sealed class FavoriteListingConfiguration
    : IEntityTypeConfiguration<FavoriteListing>
{
    public void Configure(EntityTypeBuilder<FavoriteListing> builder)
    {
        builder.HasIndex(favorite => new
            {
                favorite.UserId,
                favorite.MarketplaceListingId
            })
            .IsUnique();
    }
}
