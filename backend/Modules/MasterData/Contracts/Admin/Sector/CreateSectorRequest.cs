namespace backend.DTOs.Admin.Sector;

public class CreateSectorRequest
{
    public string Name { get; set; }
        = string.Empty;

    public string? Description { get; set; }
}
