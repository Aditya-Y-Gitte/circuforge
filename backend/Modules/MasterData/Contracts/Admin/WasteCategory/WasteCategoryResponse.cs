namespace backend.DTOs.Admin.WasteCategory;

public class WasteCategoryResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; }
        = string.Empty;

    public string? Description { get; set; }
}
