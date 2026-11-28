namespace backend.DTOs.Admin.IndustryApproval;

public class PendingIndustryResponse
{
    public Guid IndustryId { get; set; }

    public string CompanyName { get; set; }
        = string.Empty;

    public string RegistrationId { get; set; }
        = string.Empty;

    public string GSTIN { get; set; }
        = string.Empty;

    public string Status { get; set; }
        = string.Empty;
}