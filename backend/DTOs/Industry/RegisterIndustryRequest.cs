namespace backend.DTO.Industry;

public class RegisterIndustryRequest
{
    // Industry

    public string CompanyName { get; set; }
        = string.Empty;

    public string GSTIN { get; set; }
        = string.Empty;

    public string CIN { get; set; }
        = string.Empty;

    public string Email { get; set; }
        = string.Empty;

    public string RegisteredAddress { get; set; }
        = string.Empty;

    public Guid SectorId { get; set; }

    public string? Website { get; set; }

    public int EmployeeCount { get; set; }


    // Plant

    public string PlantName { get; set; }
        = string.Empty;

    public string PlantType { get; set; }
        = string.Empty;

    public string PlantAddress { get; set; }
        = string.Empty;

    public decimal AnnualCapacity { get; set; }


    // Contact

    public string ContactName { get; set; }
        = string.Empty;

    public string ContactEmail { get; set; }
        = string.Empty;

    public string ContactPhone { get; set; }
        = string.Empty;

    public string Designation { get; set; }
        = string.Empty;
}