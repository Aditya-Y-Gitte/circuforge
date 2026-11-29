namespace backend.DTOs.Payments;

/// <summary>Represents a payment submitted by a transaction buyer.</summary>
public class CreatePaymentDto
{
    public string PaymentReference { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string PaymentType { get; set; } = string.Empty;
    public string? Remarks { get; set; }
}
