namespace backend.DTOs.Common;

/// <summary>
/// Represents pagination, filtering, and sorting
/// options for list-based API endpoints.
///
/// This DTO is used by modules such as:
/// - Users
/// - Industries
/// - Plants
/// - Marketplace Listings
/// - Waste Inventories
/// - Notifications
/// </summary>
public class PaginationRequestDto
{
    private const int MaxPageSize = 100;

    private int _pageSize = 10;

    /// <summary>
    /// Requested page number.
    ///
    /// Starts from 1.
    /// </summary>
    public int PageNumber { get; set; } = 1;

    /// <summary>
    /// Number of records to return per page.
    ///
    /// The maximum allowed value is 100 to prevent
    /// excessively large database queries.
    /// </summary>
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value > MaxPageSize
            ? MaxPageSize
            : value;
    }

    /// <summary>
    /// Optional search term used to filter records.
    ///
    /// Examples:
    /// - "Plastic"
    /// - "Automotive"
    /// - "Pune"
    /// </summary>
    public string? SearchTerm { get; set; }

    /// <summary>
    /// Name of the property used for sorting.
    ///
    /// Examples:
    /// - Name
    /// - CreatedAt
    /// - CompanyName
    /// - Quantity
    /// </summary>
    public string? SortBy { get; set; }

    /// <summary>
    /// Indicates whether sorting should be applied
    /// in descending order.
    ///
    /// true  = DESC
    /// false = ASC
    /// </summary>
    public bool SortDescending { get; set; }
}