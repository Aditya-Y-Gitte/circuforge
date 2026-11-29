using Microsoft.AspNetCore.Http;

namespace backend.DTOs.TransactionDocuments;

/// <summary>Represents a transaction document upload request.</summary>
public class UploadTransactionDocumentDto
{
    public string DocumentName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public DateOnly? IssueDate { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public string? Remarks { get; set; }
    public IFormFile File { get; set; } = null!;
}
