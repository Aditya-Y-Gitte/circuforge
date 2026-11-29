namespace backend.DTOs.Admin.WasteCategory;

public class UpdateWasteCategoryRequest
{
    public string Name { get; set; }
        = string.Empty;

    public string? Description { get; set; }
}
