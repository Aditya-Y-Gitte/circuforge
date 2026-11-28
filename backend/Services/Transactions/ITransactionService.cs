using backend.DTOs.Payments;
using backend.DTOs.Shipments;
using backend.DTOs.Transactions;

namespace backend.Services.Transactions;

/// <summary>Defines transaction operations scoped to the authenticated buyer or seller.</summary>
public interface ITransactionService
{
    Task<TransactionDetailsDto> CreateFromAgreementAsync(
        Guid agreementId,
        CreateTransactionFromAgreementDto dto);
    Task<TransactionListResponseDto> GetCurrentIndustryTransactionsAsync(TransactionSearchDto request);
    Task<TransactionDetailsDto> GetVisibleTransactionAsync(Guid transactionId);
    Task<TransactionDetailsDto> RespondAsync(Guid transactionId, RespondToTransactionDto dto);
    Task<ShipmentDto> UpdateTransportAsync(Guid transactionId, UpdateTransportInformationDto dto);
    Task<TransactionDetailsDto> CompleteAsync(Guid transactionId, CompleteTransactionDto dto);
    Task<PaymentDto> AddPaymentAsync(Guid transactionId, CreatePaymentDto dto);
    Task<PaymentDto> UpdatePaymentStatusAsync(
        Guid transactionId,
        Guid paymentId,
        UpdatePaymentStatusDto dto);
}
