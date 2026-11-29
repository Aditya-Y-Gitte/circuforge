namespace backend.DTOs.Admin.Sector;

public class SectorResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; }
        = string.Empty;

    public string? Description { get; set; }
}
