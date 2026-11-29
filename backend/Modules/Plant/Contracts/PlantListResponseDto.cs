namespace backend.DTOs.Plants;

/// <summary>Represents the list response for current-industry plants.</summary>
public class PlantListResponseDto
{
    /// <summary>Gets or sets the active plants.</summary>
    public List<PlantDto> Items { get; set; } = new();
}
