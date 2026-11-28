namespace backend.Enums;

/// <summary>
/// Payment processing lifecycle.
/// </summary>
public enum PaymentStatus
{
    Pending = 1,

    Processing = 2,

    Paid = 3,

    Failed = 4,

    Refunded = 5
}