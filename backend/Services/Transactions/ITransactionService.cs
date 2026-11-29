using backend.DTOs.Payments;
using backend.DTOs.Shipments;
using backend.DTOs.Transactions;

namespace backend.Services.Transactions;

/// <summary>Defines transaction operations scoped to the authenticated buyer or seller.</summary>
public interface ITransactionService
{
    Task<TransactionDetailsDto> CreateFromAgreementAsync(
        Guid agreementId,
        CreateTransactionFromAgreementDto dto,
        CancellationToken cancellationToken = default);
    Task<TransactionListResponseDto> GetCurrentIndustryTransactionsAsync(
        TransactionSearchDto request,
        CancellationToken cancellationToken = default);
    Task<TransactionDetailsDto> GetVisibleTransactionAsync(
        Guid transactionId,
        CancellationToken cancellationToken = default);
    Task<TransactionDetailsDto> RespondAsync(
        Guid transactionId,
        RespondToTransactionDto dto,
        CancellationToken cancellationToken = default);
    Task<ShipmentDto> UpdateTransportAsync(
        Guid transactionId,
        UpdateTransportInformationDto dto,
        CancellationToken cancellationToken = default);
    Task<TransactionDetailsDto> CompleteAsync(
        Guid transactionId,
        CompleteTransactionDto dto,
        CancellationToken cancellationToken = default);
    Task<PaymentDto> AddPaymentAsync(
        Guid transactionId,
        CreatePaymentDto dto,
        CancellationToken cancellationToken = default);
    Task<PaymentDto> UpdatePaymentStatusAsync(
        Guid transactionId,
        Guid paymentId,
        UpdatePaymentStatusDto dto,
        CancellationToken cancellationToken = default);
}
