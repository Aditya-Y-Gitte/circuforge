using backend.Enums;

namespace backend.DTOs.Transactions;

/// <summary>Defines filtering, sorting, and pagination for industry transactions.</summary>
public class TransactionSearchDto
{
    /// <summary>Gets or sets whether to return buyer, seller, or all transactions.</summary>
    public string? Party { get; set; }
    /// <summary>Gets or sets an optional transaction status.</summary>
    public TransactionStatus? Status { get; set; }
    /// <summary>Gets or sets an optional inclusive start date.</summary>
    public DateOnly? FromDate { get; set; }
    /// <summary>Gets or sets an optional inclusive end date.</summary>
    public DateOnly? ToDate { get; set; }
    /// <summary>Gets or sets an optional transaction-number or company-name search.</summary>
    public string? SearchTerm { get; set; }
    /// <summary>Gets or sets the one-based page number.</summary>
    public int PageNumber { get; set; } = 1;
    /// <summary>Gets or sets the page size, from 1 through 100.</summary>
    public int PageSize { get; set; } = 20;
    /// <summary>Gets or sets the sort property.</summary>
    public string? SortBy { get; set; }
    /// <summary>Gets or sets whether sorting is descending.</summary>
    public bool SortDescending { get; set; } = true;
}
