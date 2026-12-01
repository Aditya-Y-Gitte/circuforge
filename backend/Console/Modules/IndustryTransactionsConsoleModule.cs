using backend.ConsoleApp.Authentication;
using backend.ConsoleApp.Prompts;
using backend.ConsoleApp.Rendering;
using backend.DTOs.Payments;
using backend.DTOs.Shipments;
using backend.DTOs.TransactionDocuments;
using backend.DTOs.Transactions;
using backend.Enums;
using backend.Security;
using backend.Services.Transactions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace backend.ConsoleApp.Modules;

public sealed class IndustryTransactionsConsoleModule
{
    private readonly IServiceProvider _services;

    public IndustryTransactionsConsoleModule(IServiceProvider services) =>
        _services = services ?? throw new ArgumentNullException(nameof(services));

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        await ConsoleAuthorization.RequirePolicyAsync(
            _services,
            AuthorizationPolicies.OrganizationOperationalAccess);

        while (true)
        {
            var selection = ConsolePrompt.Menu(
                "TRANSACTIONS",
                "Back",
                "Browse transactions",
                "Create from exchange agreement");
            if (selection == 0) return;
            if (selection == 1)
            {
                await ConsolePageBrowser.BrowseAsync<TransactionDto>(
                    "INDUSTRY TRANSACTIONS",
                    async page => await UseAsync<ITransactionService, TransactionListResponseDto>(
                        service => service.GetCurrentIndustryTransactionsAsync(
                            new TransactionSearchDto
                            {
                                PageNumber = page.PageNumber,
                                PageSize = page.PageSize,
                                SearchTerm = page.SearchTerm
                            },
                            cancellationToken),
                        "Loading transactions"),
                    RenderTransaction,
                    async transaction => await ShowTransactionAsync(
                        transaction.Id,
                        cancellationToken),
                    tableHeaders: ["#", "Transaction", "Seller", "Buyer", "Amount", "Status"],
                    tableRow: (item, index) => [
                        index.ToString(),
                        item.TransactionNumber,
                        item.SellerIndustryName,
                        item.BuyerIndustryName,
                        item.TotalAmount.ToString("N2"),
                        item.Status.ToString()]);
            }
            else
            {
                await CreateFromAgreementAsync(cancellationToken);
            }
        }
    }

    private async Task CreateFromAgreementAsync(CancellationToken cancellationToken)
    {
        ConsoleRenderer.Header("CREATE TRANSACTION");
        var agreementId = ConsolePrompt.GuidValue("Exchange agreement ID");
        var request = new CreateTransactionFromAgreementDto
        {
            Quantity = ConsolePrompt.DecimalValue("Quantity", min: 0.01m),
            DeliveryDate = DateOnly.FromDateTime(
                ConsolePrompt.DateValue("Delivery date", DateTime.UtcNow.Date)),
            Remarks = ConsolePrompt.Optional("Remarks")
        };
        if (!ConsolePrompt.Confirm("Create transaction from this agreement")) return;
        var transaction = await UseAsync<ITransactionService, TransactionDetailsDto>(
            service => service.CreateFromAgreementAsync(agreementId, request, cancellationToken),
            "Creating transaction");
        ConsoleRenderer.Success($"Transaction created: {transaction.TransactionNumber}.");
        ConsoleRenderer.Pause();
    }

    private async Task ShowTransactionAsync(
        Guid transactionId,
        CancellationToken cancellationToken)
    {
        var transaction = await UseAsync<ITransactionService, TransactionDetailsDto>(
            service => service.GetVisibleTransactionAsync(transactionId, cancellationToken),
            "Loading transaction");
        ConsoleRenderer.Header($"TRANSACTION {transaction.TransactionNumber}");
        System.Console.WriteLine(
            $"{transaction.SellerIndustryName} → {transaction.BuyerIndustryName}");
        System.Console.WriteLine(
            $"{transaction.Quantity} | {transaction.TotalAmount:N2} | {transaction.Status}");
        System.Console.WriteLine(
            $"Paid {transaction.PaidAmount:N2} | outstanding {transaction.OutstandingAmount:N2}");
        System.Console.WriteLine($"Delivery date: {transaction.DeliveryDate:yyyy-MM-dd}");
        foreach (var shipment in transaction.Shipments)
        {
            System.Console.WriteLine(
                $"\nShipment {shipment.ShipmentNumber}: {shipment.Status} | " +
                $"{shipment.TransporterName} | ETA {shipment.EstimatedArrival:g}");
        }
        foreach (var payment in transaction.Payments)
        {
            System.Console.WriteLine(
                $"\nPayment {payment.PaymentReference}: {payment.Amount:N2} | {payment.Status}");
        }

        var isAdmin = await IsOrganizationAdminAsync();
        var isBuyer = transaction.CurrentUserParty.Equals(
            "Buyer",
            StringComparison.OrdinalIgnoreCase);
        var isSeller = transaction.CurrentUserParty.Equals(
            "Seller",
            StringComparison.OrdinalIgnoreCase);
        var actions = new List<string> { "Back" };
        if (transaction.Status == TransactionStatus.Created) actions.Add("Respond to transaction");
        if (isSeller) actions.Add("Update transport");
        if (isBuyer &&
            (transaction.OutstandingAmount > 0 || transaction.PaidAmount > 0))
            actions.Add("Record payment or refund");
        if (isAdmin && transaction.Payments.Count > 0) actions.Add("Update payment status");
        if (transaction.Status is not (TransactionStatus.Completed or TransactionStatus.Cancelled))
            actions.Add("Complete transaction");
        actions.Add("Upload document");
        if (transaction.Documents.Count > 0) actions.Add("Download document");

        var selection = ConsolePrompt.Menu("TRANSACTION ACTIONS", actions.ToArray());
        if (selection == 0) return;
        var selectedAction = actions[selection];
        switch (selectedAction)
        {
            case "Respond to transaction":
                await RespondAsync(transaction, cancellationToken);
                break;
            case "Update transport":
                await UpdateTransportAsync(transaction, cancellationToken);
                break;
            case "Record payment or refund":
                await RecordPaymentAsync(transaction, cancellationToken);
                break;
            case "Update payment status":
                await UpdatePaymentStatusAsync(transaction, cancellationToken);
                break;
            case "Complete transaction":
                await CompleteAsync(transaction, cancellationToken);
                break;
            case "Upload document":
                await UploadDocumentAsync(transaction, cancellationToken);
                break;
            case "Download document":
                await DownloadDocumentAsync(transaction, cancellationToken);
                break;
        }
    }

    private async Task RespondAsync(
        TransactionDetailsDto transaction,
        CancellationToken cancellationToken)
    {
        var action = ConsolePrompt.Menu(
            "TRANSACTION RESPONSE",
            "Confirm",
            "Cancel");
        await UseAsync<ITransactionService, TransactionDetailsDto>(
            service => service.RespondAsync(
                transaction.Id,
                new RespondToTransactionDto
                {
                    Action = action == 0 ? "Confirm" : "Cancel",
                    Remarks = ConsolePrompt.Optional("Remarks")
                },
                cancellationToken),
            "Submitting transaction response");
        ConsoleRenderer.Success("Transaction response recorded.");
        ConsoleRenderer.Pause();
    }

    private async Task UpdateTransportAsync(
        TransactionDetailsDto transaction,
        CancellationToken cancellationToken)
    {
        var shipment = transaction.Shipments.Count == 0
            ? null
            : SelectShipment(transaction.Shipments);
        var dispatch = DateTime.SpecifyKind(
            ConsolePrompt.DateValue("Dispatch date", DateTime.UtcNow.Date),
            DateTimeKind.Utc);
        var eta = DateTime.SpecifyKind(
            ConsolePrompt.DateValue(
                "Estimated arrival date",
                dispatch.Date),
            DateTimeKind.Utc);
        var shipmentStatuses = (ShipmentStatus[])Enum.GetValues(typeof(ShipmentStatus));
        var status = shipmentStatuses[ConsolePrompt.Menu(
            "SHIPMENT STATUS",
            Enum.GetNames(typeof(ShipmentStatus)))];
        var request = new UpdateTransportInformationDto
        {
            ShipmentId = shipment?.Id,
            TransporterName = ConsolePrompt.Required("Transporter name"),
            VehicleNumber = ConsolePrompt.Required("Vehicle number"),
            DriverName = ConsolePrompt.Required("Driver name"),
            DriverPhone = ConsolePrompt.RequiredPhone("Driver phone"),
            Quantity = ConsolePrompt.DecimalValue("Quantity", min: 0.01m),
            DispatchDateTime = dispatch,
            EstimatedArrival = eta,
            ActualArrival = status == ShipmentStatus.Delivered
                ? DateTime.SpecifyKind(
                    ConsolePrompt.DateValue("Actual arrival date", dispatch.Date),
                    DateTimeKind.Utc)
                : null,
            CurrentLocation = ConsolePrompt.Optional("Current location"),
            Status = status,
            TrackingUrl = ConsolePrompt.OptionalUrl("Tracking URL"),
            Remarks = ConsolePrompt.Optional("Remarks")
        };
        await UseAsync<ITransactionService, ShipmentDto>(
            service => service.UpdateTransportAsync(
                transaction.Id,
                request,
                cancellationToken),
            "Updating transport information");
        ConsoleRenderer.Success("Transport information updated.");
        ConsoleRenderer.Pause();
    }

    private async Task RecordPaymentAsync(
        TransactionDetailsDto transaction,
        CancellationToken cancellationToken)
    {
        var type = ConsolePrompt.Menu(
            "PAYMENT TYPE",
            "Payment",
            "Refund");
        var isRefund = type == 1;
        var maximumAmount = isRefund
            ? transaction.PaidAmount
            : transaction.OutstandingAmount;
        if (maximumAmount <= 0)
        {
            System.Console.WriteLine(
                isRefund
                    ? "There is no paid amount available to refund."
                    : "There is no outstanding amount to pay.");
            ConsoleRenderer.Pause();
            return;
        }

        var request = new CreatePaymentDto
        {
            PaymentReference = ConsolePrompt.Required("Payment reference"),
            Amount = ConsolePrompt.DecimalValue(
                "Amount",
                min: 0.01m,
                max: maximumAmount),
            PaymentDate = DateTime.SpecifyKind(
                ConsolePrompt.DateValue("Payment date"),
                DateTimeKind.Utc),
            PaymentMethod = ConsolePrompt.Required("Payment method"),
            PaymentType = isRefund ? "Refund" : "Payment",
            Remarks = ConsolePrompt.Optional("Remarks")
        };
        if (!ConsolePrompt.Confirm("Submit this payment")) return;
        await UseAsync<ITransactionService, PaymentDto>(
            service => service.AddPaymentAsync(transaction.Id, request, cancellationToken),
            "Recording payment");
        ConsoleRenderer.Success("Payment submitted for verification.");
        ConsoleRenderer.Pause();
    }

    private async Task UpdatePaymentStatusAsync(
        TransactionDetailsDto transaction,
        CancellationToken cancellationToken)
    {
        await ConsoleAuthorization.RequirePolicyAsync(
            _services,
            AuthorizationPolicies.OrganizationAdmin);
        var payment = Select(
            "SELECT PAYMENT",
            transaction.Payments,
            item => $"{item.PaymentReference} | {item.Amount:N2} | {item.Status}");
        var allowedStatuses = payment.Status switch
        {
            PaymentStatus.Pending => new[]
            {
                PaymentStatus.Processing,
                PaymentStatus.Paid,
                PaymentStatus.Failed,
                PaymentStatus.Cancelled
            },
            PaymentStatus.Processing => new[]
            {
                PaymentStatus.Paid,
                PaymentStatus.Failed,
                PaymentStatus.Cancelled
            },
            PaymentStatus.Paid => new[] { PaymentStatus.Refunded },
            _ => Array.Empty<PaymentStatus>()
        };
        if (payment.PaymentType.Equals("Refund", StringComparison.OrdinalIgnoreCase) &&
            payment.Status is PaymentStatus.Pending or PaymentStatus.Processing)
        {
            allowedStatuses = new[] { PaymentStatus.Refunded };
        }
        if (allowedStatuses.Length == 0)
        {
            System.Console.WriteLine(
                "This payment has no valid status transitions.");
            ConsoleRenderer.Pause();
            return;
        }
        var paymentStatuses = allowedStatuses;
        var target = paymentStatuses[ConsolePrompt.Menu(
            "NEW PAYMENT STATUS",
            paymentStatuses.Select(status => status.ToString()).ToArray())];
        await UseAsync<ITransactionService, PaymentDto>(
            service => service.UpdatePaymentStatusAsync(
                transaction.Id,
                payment.Id,
                new UpdatePaymentStatusDto
                {
                    Status = target,
                    Remarks = ConsolePrompt.Optional("Remarks")
                },
                cancellationToken),
            "Updating payment status");
        ConsoleRenderer.Success("Payment status updated.");
        ConsoleRenderer.Pause();
    }

    private async Task CompleteAsync(
        TransactionDetailsDto transaction,
        CancellationToken cancellationToken)
    {
        if (!ConsolePrompt.Confirm(
            "Confirm transaction completion",
            false))
        {
            return;
        }
        var request = new CompleteTransactionDto
        {
            Remarks = ConsolePrompt.Optional("Completion remarks"),
            ActualArrival = ConsolePrompt.Confirm(
                "Enter actual arrival date",
                false)
                ? DateTime.SpecifyKind(
                    ConsolePrompt.DateValue("Actual arrival date"),
                    DateTimeKind.Utc)
                : null
        };
        await UseAsync<ITransactionService, TransactionDetailsDto>(
            service => service.CompleteAsync(transaction.Id, request, cancellationToken),
            "Completing transaction");
        ConsoleRenderer.Success("Transaction completion recorded.");
        ConsoleRenderer.Pause();
    }

    private async Task UploadDocumentAsync(
        TransactionDetailsDto transaction,
        CancellationToken cancellationToken)
    {
        var path = ConsolePrompt.Required("Document file path").Trim('"');
        if (!File.Exists(path)) throw new FileNotFoundException("Document file not found.", path);
        await using var stream = File.OpenRead(path);
        var file = new FormFile(stream, 0, stream.Length, "File", Path.GetFileName(path))
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/octet-stream"
        };
        var request = new UploadTransactionDocumentDto
        {
            DocumentName = ConsolePrompt.Required("Document name"),
            DocumentType = ConsolePrompt.Required("Document type"),
            IssueDate = ConsolePrompt.Confirm("Enter issue date", false)
                ? DateOnly.FromDateTime(ConsolePrompt.DateValue("Issue date"))
                : null,
            ExpiryDate = ConsolePrompt.Confirm("Enter expiry date", false)
                ? DateOnly.FromDateTime(ConsolePrompt.DateValue("Expiry date"))
                : null,
            Remarks = ConsolePrompt.Optional("Remarks"),
            File = file
        };
        await UseAsync<ITransactionDocumentService, TransactionDocumentDto>(
            service => service.UploadAsync(transaction.Id, request, cancellationToken),
            "Uploading transaction document");
        ConsoleRenderer.Success("Transaction document uploaded.");
        ConsoleRenderer.Pause();
    }

    private async Task DownloadDocumentAsync(
        TransactionDetailsDto transaction,
        CancellationToken cancellationToken)
    {
        var document = Select(
            "SELECT DOCUMENT",
            transaction.Documents,
            item => $"{item.DocumentName} ({item.DocumentType})");
        var download = await UseAsync<ITransactionDocumentService, StoredTransactionDocumentDownloadDto>(
            service => service.OpenAsync(document.Id, cancellationToken),
            "Downloading transaction document");
        using (download)
        {
            var directory = Path.Combine(
                Environment.CurrentDirectory,
                "console-output",
                "transaction-documents");
            Directory.CreateDirectory(directory);
            var path = Path.Combine(
                directory,
                $"{Guid.NewGuid():N}_{Path.GetFileName(download.DownloadFileName)}");
            await using var output = File.Create(path);
            await download.Content.CopyToAsync(output, cancellationToken);
            ConsoleRenderer.Success($"Document saved to {path}");
        }
        ConsoleRenderer.Pause();
    }

    private static ShipmentDto? SelectShipment(IReadOnlyList<ShipmentDto> shipments)
    {
        var options = new List<string> { "Create a new shipment" };
        options.AddRange(shipments.Select(x => $"{x.ShipmentNumber} ({x.Status})"));
        var choice = ConsolePrompt.Menu("SELECT SHIPMENT", options.ToArray());
        return choice == 0 ? null : shipments[choice - 1];
    }

    private async Task<bool> IsOrganizationAdminAsync()
    {
        try
        {
            await ConsoleAuthorization.RequirePolicyAsync(
                _services,
                AuthorizationPolicies.OrganizationAdmin);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static T Select<T>(string title, IReadOnlyList<T> items, Func<T, string> render)
    {
        if (items.Count == 0)
        {
            throw new InvalidOperationException("There are no selectable records.");
        }
        return items[ConsolePrompt.Menu(title, items.Select(render).ToArray())];
    }

    private static void RenderTransaction(TransactionDto item, int index) =>
        System.Console.WriteLine(
            $"{index}. {item.TransactionNumber} | {item.SellerIndustryName} → " +
            $"{item.BuyerIndustryName} | {item.TotalAmount:N2} | {item.Status}");

    private async Task<T> UseAsync<TService, T>(
        Func<TService, Task<T>> action,
        string operation)
        where TService : notnull
    {
        using var scope = _services.CreateScope();
        return await ConsoleRenderer.WithLoadingAsync(
            operation,
            () => action(scope.ServiceProvider.GetRequiredService<TService>()));
    }
}
