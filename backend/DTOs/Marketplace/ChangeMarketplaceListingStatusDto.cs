using System.ComponentModel.DataAnnotations;

namespace backend.DTOs.Marketplace;
/// <summary>Represents a request to change an owned listing's lifecycle status.</summary>
public class ChangeMarketplaceListingStatusDto
{
    [Required]
    [StringLength(50)]
    public string Status { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Reason { get; set; }
}
