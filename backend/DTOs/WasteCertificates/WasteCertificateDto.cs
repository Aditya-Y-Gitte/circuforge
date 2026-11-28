namespace backend.DTOs.WasteCertificates;
/// <summary>Represents a buyer-visible waste certificate.</summary>
public class WasteCertificateDto
{
    public Guid Id { get; set; }
    public string CertificateName { get; set; } = string.Empty;
    public string CertificateNumber { get; set; } = string.Empty;
    public string CertificateType { get; set; } = string.Empty;
    public string LaboratoryName { get; set; } = string.Empty;
    public DateOnly IssueDate { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public string FileUrl { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool IsBuyerVisible { get; set; }
    public string? Remarks { get; set; }
}
