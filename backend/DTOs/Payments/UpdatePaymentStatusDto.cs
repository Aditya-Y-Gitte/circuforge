using backend.Enums;

namespace backend.DTOs.Payments;

/// <summary>Represents a controlled payment-status transition.</summary>
public class UpdatePaymentStatusDto
{
    public PaymentStatus Status { get; set; }
    public string? Remarks { get; set; }
}
