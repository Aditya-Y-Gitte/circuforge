namespace backend.DTOs.Admin.WasteCategory;

public class CreateWasteCategoryRequest
{
    public string Name { get; set; }
        = string.Empty;

    public string? Description { get; set; }
}
