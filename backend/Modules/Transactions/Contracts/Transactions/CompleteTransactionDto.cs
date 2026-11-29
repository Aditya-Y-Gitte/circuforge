namespace backend.DTOs.Transactions;

/// <summary>Represents buyer acknowledgement and transaction completion information.</summary>
public class CompleteTransactionDto
{
    /// <summary>Gets or sets optional completion remarks.</summary>
    public string? Remarks { get; set; }
    /// <summary>Gets or sets the actual arrival timestamp when not already recorded.</summary>
    public DateTime? ActualArrival { get; set; }
}
