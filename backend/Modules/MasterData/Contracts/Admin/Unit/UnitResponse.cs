namespace backend.DTOs.Admin.Unit;

public class UnitResponse
{
    public Guid Id { get; set; }

    public string Code { get; set; }
        = string.Empty;

    public string Name { get; set; }
        = string.Empty;

    public string? Symbol { get; set; }
}
