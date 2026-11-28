namespace backend.DTOs.Transactions;

/// <summary>Represents confirmation or cancellation of a newly created transaction.</summary>
public class RespondToTransactionDto
{
    /// <summary>Gets or sets Confirm or Cancel.</summary>
    public string Action { get; set; } = string.Empty;
    /// <summary>Gets or sets optional response remarks.</summary>
    public string? Remarks { get; set; }
}
