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
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/transactions")]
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
        [FromBody] CreateTransactionFromAgreementDto dto,
        CancellationToken cancellationToken) =>
        Ok(await _service.CreateFromAgreementAsync(
            agreementId,
            dto,
            cancellationToken));

    [HttpGet]
    public async Task<ActionResult<TransactionListResponseDto>> List(
        [FromQuery] TransactionSearchDto request,
        CancellationToken cancellationToken) =>
        Ok(await _service.GetCurrentIndustryTransactionsAsync(
            request,
            cancellationToken));

    [HttpGet("{transactionId:guid}")]
    public async Task<ActionResult<TransactionDetailsDto>> Details(
        Guid transactionId,
        CancellationToken cancellationToken) =>
        Ok(await _service.GetVisibleTransactionAsync(
            transactionId,
            cancellationToken));

    [HttpPost("{transactionId:guid}/respond")]
    public async Task<ActionResult<TransactionDetailsDto>> Respond(
        Guid transactionId,
        [FromBody] RespondToTransactionDto dto,
        CancellationToken cancellationToken) =>
        Ok(await _service.RespondAsync(
            transactionId,
            dto,
            cancellationToken));

    [HttpPut("{transactionId:guid}/transport")]
    public async Task<ActionResult<ShipmentDto>> Transport(
        Guid transactionId,
        [FromBody] UpdateTransportInformationDto dto,
        CancellationToken cancellationToken) =>
        Ok(await _service.UpdateTransportAsync(
            transactionId,
            dto,
            cancellationToken));

    [HttpPost("{transactionId:guid}/complete")]
    public async Task<ActionResult<TransactionDetailsDto>> Complete(
        Guid transactionId,
        [FromBody] CompleteTransactionDto dto,
        CancellationToken cancellationToken) =>
        Ok(await _service.CompleteAsync(
            transactionId,
            dto,
            cancellationToken));

    [HttpPost("{transactionId:guid}/payments")]
    public async Task<ActionResult<PaymentDto>> AddPayment(
        Guid transactionId,
        [FromBody] CreatePaymentDto dto,
        CancellationToken cancellationToken)
    {
        var payment = await _service.AddPaymentAsync(
            transactionId,
            dto,
            cancellationToken);
        return Created($"/api/v1/transactions/{transactionId}", payment);
    }

    [HttpPatch("{transactionId:guid}/payments/{paymentId:guid}/status")]
    [Authorize(Policy = AuthorizationPolicies.OrganizationAdmin)]
    public async Task<ActionResult<PaymentDto>> UpdatePaymentStatus(
        Guid transactionId,
        Guid paymentId,
        [FromBody] UpdatePaymentStatusDto dto,
        CancellationToken cancellationToken) =>
        Ok(await _service.UpdatePaymentStatusAsync(
            transactionId,
            paymentId,
            dto,
            cancellationToken));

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
