namespace backend.DTOs.IndustryDocuments;

/// <summary>
/// Represents a document uploaded by an industry.
///
/// Industry documents typically include:
/// - Business licenses
/// - Environmental clearances
/// - Pollution control certificates
/// - Registration documents
/// - ESG supporting documents
/// - Compliance-related files
///
/// This DTO is returned when document information is requested.
/// </summary>
public class IndustryDocumentDto
{
    /// <summary>
    /// Unique identifier of the document.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Identifier of the industry that owns the document.
    /// </summary>
    public Guid IndustryId { get; set; }

    /// <summary>
    /// Display name of the uploaded document.
    /// Example:
    /// "Pollution Control Board Certificate".
    /// </summary>
    public string DocumentName { get; set; } = string.Empty;

    /// <summary>
    /// Classification of the document.
    /// Example:
    /// License, Certificate, Registration, ESG Report.
    /// </summary>
    public string DocumentType { get; set; } = string.Empty;

    /// <summary>
    /// Storage location of the uploaded file.
    /// </summary>
    public string FileUrl { get; set; } = string.Empty;

    /// <summary>
    /// MIME type or file format.
    /// Example:
    /// application/pdf,
    /// image/png.
    /// </summary>
    public string FileType { get; set; } = string.Empty;

    /// <summary>
    /// Size of the uploaded file in bytes.
    /// </summary>
    public long FileSize { get; set; }

    /// <summary>
    /// Expiration date of the document, if applicable.
    ///
    /// Example:
    /// Pollution control certificates
    /// may require periodic renewal.
    /// </summary>
    public DateOnly? ExpiryDate { get; set; }

    /// <summary>
    /// Current document status.
    ///
    /// Example:
    /// Active,
    /// Expired,
    /// Under Review,
    /// Rejected.
    /// </summary>
    public string Status { get; set; } = string.Empty;
}
