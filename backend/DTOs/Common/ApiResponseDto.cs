namespace backend.DTOs.Common;

/// <summary>
/// Standard API response wrapper used throughout
/// the Circuforge backend.
///
/// Provides a consistent response structure for
/// both successful and failed operations.
/// </summary>
/// <typeparam name="T">
/// Type of data returned in the response.
/// </typeparam>
public class ApiResponseDto<T>
{
    /// <summary>
    /// Indicates whether the request
    /// completed successfully.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Human-readable message describing
    /// the result of the operation.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Response payload returned by the API.
    ///
    /// Will be null when no data is returned.
    /// </summary>
    public T? Data { get; set; }

    /// <summary>
    /// Collection of validation, business,
    /// or processing errors.
    ///
    /// Usually populated when Success = false.
    /// </summary>
    public List<string> Errors { get; set; } = new();
}