using Microsoft.AspNetCore.Http;

namespace backend.DTOs.Registration;

/// <summary>
/// Applicant credentials and a new document, supplied only as multipart form
/// data so the tracking secret never appears in a URL.
/// </summary>
public sealed class UploadRegistrationApplicationDocumentDto
{
    public string ApplicationReference { get; set; } = string.Empty;
    public string TrackingSecret { get; set; } = string.Empty;
    public string DocumentName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public IFormFile File { get; set; } = null!;
}
