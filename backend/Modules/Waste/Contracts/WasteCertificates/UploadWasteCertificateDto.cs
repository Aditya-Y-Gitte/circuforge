using Microsoft.AspNetCore.Http;

namespace backend.DTOs.WasteCertificates;

/// <summary>Represents a certificate and file uploaded for waste inventory.</summary>
public class UploadWasteCertificateDto
{
    public string CertificateName { get; set; } = string.Empty;
    public string CertificateNumber { get; set; } = string.Empty;
    public string CertificateType { get; set; } = string.Empty;
    public string LaboratoryName { get; set; } = string.Empty;
    public DateOnly IssueDate { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public bool IsBuyerVisible { get; set; } = true;
    public string? Remarks { get; set; }
    public IFormFile File { get; set; } = null!;
}
