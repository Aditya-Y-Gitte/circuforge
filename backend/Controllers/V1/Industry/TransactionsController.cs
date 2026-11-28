using backend.DTOs.Payments;
using backend.DTOs.Shipments;
using backend.DTOs.TransactionDocuments;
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
    private readonly ITransactionDocumentService _documents;

    public TransactionsController(
        ITransactionService service,
        ITransactionDocumentService documents)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _documents = documents ?? throw new ArgumentNullException(nameof(documents));
    }

    [HttpPost("from-agreement/{agreementId:guid}")]
    public async Task<ActionResult<TransactionDetailsDto>> CreateFromAgreement(
        Guid agreementId,
        [FromBody] CreateTransactionFromAgreementDto dto) =>
        Ok(await _service.CreateFromAgreementAsync(agreementId, dto));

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

    [HttpPatch("{transactionId:guid}/payments/{paymentId:guid}/status")]
    [Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
    public async Task<ActionResult<PaymentDto>> UpdatePaymentStatus(
        Guid transactionId,
        Guid paymentId,
        [FromBody] UpdatePaymentStatusDto dto) =>
        Ok(await _service.UpdatePaymentStatusAsync(
            transactionId,
            paymentId,
            dto));

    [HttpPost("{transactionId:guid}/documents")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<TransactionDocumentDto>> UploadDocument(
        Guid transactionId,
        [FromForm] UploadTransactionDocumentDto request,
        CancellationToken cancellationToken)
    {
        var document = await _documents.UploadAsync(
            transactionId,
            request,
            cancellationToken);
        return CreatedAtAction(
            nameof(DownloadDocument),
            new { documentId = document.Id },
            document);
    }

    [HttpGet("documents/{documentId:guid}/download")]
    public async Task<IActionResult> DownloadDocument(
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var document = await _documents.OpenAsync(
            documentId,
            cancellationToken);
        return File(
            document.Content,
            document.ContentType,
            document.DownloadFileName);
    }
}
