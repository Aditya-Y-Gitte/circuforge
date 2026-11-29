using backend.Enums;

namespace backend.DTOs.Payments;

/// <summary>Represents a payment recorded against a transaction.</summary>
public class PaymentDto
{
    public Guid Id { get; set; }
    public string PaymentReference { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string PaymentType { get; set; } = string.Empty;
    public PaymentStatus Status { get; set; }
    public string? Remarks { get; set; }
}
