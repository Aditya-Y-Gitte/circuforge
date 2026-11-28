namespace backend.DTOs.Admin.IndustryApproval;

public class IndustryApprovalDetailResponse
{
    public Guid IndustryId { get; set; }

    public string CompanyName { get; set; }
        = string.Empty;

    public string RegistrationId { get; set; }
        = string.Empty;

    public string GSTIN { get; set; }
        = string.Empty;

    public string CIN { get; set; }
        = string.Empty;

    public string Email { get; set; }
        = string.Empty;

    public string RegisteredAddress { get; set; }
        = string.Empty;

    public string Status { get; set; }
        = string.Empty;

    public string SectorName { get; set; }
        = string.Empty;
}