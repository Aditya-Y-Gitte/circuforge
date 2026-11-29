namespace backend.Enums;

/// <summary>
/// Lifecycle of a material exchange transaction.
/// </summary>
public enum TransactionStatus
{
    Created = 1,

    Confirmed = 2,

    Dispatched = 3,

    InTransit = 4,

    Delivered = 5,

    Completed = 6,

    Cancelled = 7
}
