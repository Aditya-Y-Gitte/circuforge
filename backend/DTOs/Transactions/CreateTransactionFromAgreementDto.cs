namespace backend.DTOs.Transactions;

/// <summary>Defines a transaction quantity and delivery date under an agreement.</summary>
public class CreateTransactionFromAgreementDto
{
    public decimal Quantity { get; set; }
    public DateOnly DeliveryDate { get; set; }
    public string? Remarks { get; set; }
}
