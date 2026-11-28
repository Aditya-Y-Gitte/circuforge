namespace backend.DTOs.Common;

/// <summary>
/// Represents a paginated result returned from the API.
///
/// Includes both the current page data and
/// pagination metadata required for UI navigation.
/// </summary>
/// <typeparam name="T">
/// Type of records returned within the response.
/// </typeparam>
public class PaginationResponseDto<T>
{
    /// <summary>
    /// Collection of records for the current page.
    /// </summary>
    public List<T> Items { get; set; } = new();

    /// <summary>
    /// Current page number.
    /// </summary>
    public int PageNumber { get; set; }

    /// <summary>
    /// Number of records per page.
    /// </summary>
    public int PageSize { get; set; }

    /// <summary>
    /// Total number of records matching
    /// the search criteria.
    /// </summary>
    public long TotalRecords { get; set; }

    /// <summary>
    /// Total number of pages available.
    /// </summary>
    public int TotalPages { get; set; }

    /// <summary>
    /// Indicates whether a previous page exists.
    /// </summary>
    public bool HasPreviousPage => PageNumber > 1;

    /// <summary>
    /// Indicates whether a next page exists.
    /// </summary>
    public bool HasNextPage => PageNumber < TotalPages;
}