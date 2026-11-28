using backend.DTOs.MaterialPassports;
using backend.DTOs.WasteCertificates;
namespace backend.DTOs.Marketplace;
/// <summary>Represents detailed public or owner-visible listing information.</summary>
public class MarketplaceListingDetailsDto : MarketplaceListingDto
{
    public string Description { get; set; } = string.Empty;
    public decimal ReservedQuantity { get; set; }
    public string Classification { get; set; } = string.Empty;
    public string? InventoryDescription { get; set; }
    public string? StorageLocation { get; set; }
    public int TotalViews { get; set; }
    public int TotalInquiries { get; set; }
    public bool IsOwner { get; set; }
    public MaterialPassportDto? MaterialPassport { get; set; }
    public List<WasteCertificateDto> Certificates { get; set; } = new();
}
