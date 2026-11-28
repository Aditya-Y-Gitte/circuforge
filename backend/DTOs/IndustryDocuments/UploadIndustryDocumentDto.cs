using Microsoft.AspNetCore.Http;

namespace backend.DTOs.IndustryDocuments;

/// <summary>Represents a secure current-industry document upload.</summary>
public class UploadIndustryDocumentDto
{
    public string DocumentName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public DateOnly? ExpiryDate { get; set; }
    public IFormFile File { get; set; } = null!;
}
