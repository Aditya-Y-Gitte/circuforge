using backend.DTOs.Payments;
using backend.DTOs.Shipments;
using backend.DTOs.Transactions;
using backend.Security;
using backend.Services.Transactions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

/// <summary>Exposes transactions visible to the authenticated buyer or seller industry.</summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.OrganizationOperationalAccess)]
[Route("api/transactions")]
public class TransactionsController : ControllerBase
{
    private readonly ITransactionService _service;

    public TransactionsController(ITransactionService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<TransactionListResponseDto>> List(
        [FromQuery] TransactionSearchDto request) =>
        Ok(await _service.GetCurrentIndustryTransactionsAsync(request));

    [HttpGet("{transactionId:guid}")]
    public async Task<ActionResult<TransactionDetailsDto>> Details(
        Guid transactionId) =>
        Ok(await _service.GetVisibleTransactionAsync(transactionId));

    [HttpPost("{transactionId:guid}/respond")]
    public async Task<ActionResult<TransactionDetailsDto>> Respond(
        Guid transactionId,
        [FromBody] RespondToTransactionDto dto) =>
        Ok(await _service.RespondAsync(transactionId, dto));

    [HttpPut("{transactionId:guid}/transport")]
    public async Task<ActionResult<ShipmentDto>> Transport(
        Guid transactionId,
        [FromBody] UpdateTransportInformationDto dto) =>
        Ok(await _service.UpdateTransportAsync(transactionId, dto));

    [HttpPost("{transactionId:guid}/complete")]
    public async Task<ActionResult<TransactionDetailsDto>> Complete(
        Guid transactionId,
        [FromBody] CompleteTransactionDto dto) =>
        Ok(await _service.CompleteAsync(transactionId, dto));

    [HttpPost("{transactionId:guid}/payments")]
    public async Task<ActionResult<PaymentDto>> AddPayment(Guid transactionId, [FromBody] CreatePaymentDto dto)
    {
        var payment = await _service.AddPaymentAsync(transactionId, dto);
        return Created($"/api/transactions/{transactionId}", payment);
    }
}
