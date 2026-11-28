using backend.Enums;
using backend.DTOs.Payments;
using backend.DTOs.Shipments;
using backend.DTOs.TransactionDocuments;

namespace backend.DTOs.Transactions;

/// <summary>Represents complete transaction details visible to a buyer or seller.</summary>
public class TransactionDetailsDto : TransactionDto
{
    public string PaymentTerms { get; set; } = string.Empty;
    public string TransportResponsibility { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal OutstandingAmount { get; set; }
    public List<PaymentDto> Payments { get; set; } = new();
    public List<ShipmentDto> Shipments { get; set; } = new();
    public List<TransactionDocumentDto> Documents { get; set; } = new();
}
