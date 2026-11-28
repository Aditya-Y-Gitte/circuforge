namespace backend.DTOs.Common;

/// <summary>
/// Represents the outcome of an operation that does not return
/// a dedicated resource response.
/// </summary>
public class OperationResultDto
{
    /// <summary>
    /// Gets or sets a value indicating whether the operation
    /// completed successfully.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets a human-readable message describing
    /// the operation result.
    /// </summary>
    public string Message { get; set; }
        = string.Empty;
}