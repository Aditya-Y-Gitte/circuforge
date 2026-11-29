using backend.Data;
using backend.DTOs.Payments;
using backend.DTOs.Shipments;
using backend.DTOs.TransactionDocuments;
using backend.DTOs.Transactions;
using backend.Enums;
using backend.Models.Transactions;
using backend.Services.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace backend.Services.Transactions;

/// <summary>Provides buyer- and seller-scoped transaction workflows.</summary>
public class TransactionService : ITransactionService
{
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public TransactionService(ApplicationDbContext db, ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public async Task<TransactionDetailsDto> CreateFromAgreementAsync(
        Guid agreementId,
        CreateTransactionFromAgreementDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (agreementId == Guid.Empty)
            throw new ArgumentException(
                "Agreement identifier is required.",
                nameof(agreementId));
        if (dto.Quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(dto.Quantity));
        var industryId = CurrentIndustryId();
        var today = DateOnly.FromDateTime(_clock.UtcNow);
        if (dto.DeliveryDate < today)
            throw new ArgumentException(
                "Delivery date cannot be in the past.",
                nameof(dto.DeliveryDate));

        var agreement = await _db.ExchangeAgreements
            .Include(item => item.ExchangeProposal)
                .ThenInclude(proposal => proposal.ExchangeMatch)
                    .ThenInclude(match => match.MarketplaceListing)
                        .ThenInclude(listing => listing.WasteInventory)
            .FirstOrDefaultAsync(item =>
                item.Id == agreementId &&
                !item.IsDeleted &&
                !item.ExchangeProposal.IsDeleted,
                cancellationToken)
            ?? throw new KeyNotFoundException("Agreement was not found.");
        if (industryId != agreement.ExchangeProposal.SellerIndustryId &&
            industryId != agreement.ExchangeProposal.BuyerIndustryId)
        {
            throw new KeyNotFoundException(
                "Agreement was not found for the current industry.");
        }
        await EnsureActiveIndustriesAsync(
            agreement.ExchangeProposal.SellerIndustryId,
            agreement.ExchangeProposal.BuyerIndustryId,
            cancellationToken);
        if (agreement.Status != "Active")
            throw new InvalidOperationException(
                "Transactions can only be created under active agreements.");
        if (agreement.ExpiryDate.HasValue && agreement.ExpiryDate.Value < today)
            throw new InvalidOperationException("The agreement has expired.");
        if (agreement.ExpiryDate.HasValue &&
            dto.DeliveryDate > agreement.ExpiryDate.Value)
            throw new ArgumentException(
                "Delivery date cannot be after the agreement expiry date.",
                nameof(dto.DeliveryDate));

        var activeQuantity = await _db.Transactions
            .Where(item =>
                item.ExchangeAgreementId == agreementId &&
                !item.IsDeleted &&
                item.Status != TransactionStatus.Cancelled)
            .SumAsync(item => (decimal?)item.Quantity, cancellationToken) ?? 0;
        if (dto.Quantity > agreement.ApprovedQuantity - activeQuantity)
            throw new InvalidOperationException(
                "Requested quantity exceeds the agreement's remaining quantity.");

        var listing = agreement.ExchangeProposal.ExchangeMatch.MarketplaceListing;
        var inventory = listing.WasteInventory;
        if (listing.IsDeleted || inventory.IsDeleted ||
            listing.Status is not ("Published" or "Reserved"))
        {
            throw new InvalidOperationException(
                "The listing or its inventory is no longer available.");
        }
        if (dto.Quantity > listing.AvailableQuantity - listing.ReservedQuantity ||
            dto.Quantity > inventory.AvailableQuantity)
        {
            throw new InvalidOperationException(
                "Requested quantity exceeds currently available inventory.");
        }

        listing.ReservedQuantity += dto.Quantity;
        inventory.ReservedQuantity += dto.Quantity;
        inventory.AvailableQuantity -= dto.Quantity;
        if (listing.AvailableQuantity - listing.ReservedQuantity <= 0)
            listing.Status = "Reserved";
        inventory.Status = inventory.AvailableQuantity <= 0
            ? "OutOfStock"
            : "Available";

        var proposal = agreement.ExchangeProposal;
        var transaction = new Transaction
        {
            Id = Guid.NewGuid(),
            ExchangeAgreementId = agreement.Id,
            TransactionNumber = CreateNumber("TXN"),
            SellerIndustryId = proposal.SellerIndustryId,
            BuyerIndustryId = proposal.BuyerIndustryId,
            Quantity = dto.Quantity,
            InventoryReserved = true,
            PricePerUnit = agreement.ApprovedPricePerUnit,
            TotalAmount = dto.Quantity * agreement.ApprovedPricePerUnit,
            DeliveryDate = dto.DeliveryDate,
            PaymentTerms = proposal.PaymentTerms,
            TransportResponsibility = proposal.TransportResponsibility,
            Status = TransactionStatus.Created,
            Remarks = Optional(dto.Remarks),
            CreatedAt = _clock.UtcNow,
            CreatedByUserId = _currentUser.UserId,
            IsDeleted = false
        };
        await _db.Transactions.AddAsync(transaction, cancellationToken);
        await SaveWithConcurrencyHandlingAsync(cancellationToken);
        return await BuildDetailsAsync(
            transaction.Id,
            industryId,
            cancellationToken);
    }

    public async Task<TransactionListResponseDto> GetCurrentIndustryTransactionsAsync(
        TransactionSearchDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidatePaging(request.PageNumber, request.PageSize);
        var industryId = CurrentIndustryId();
        var query = _db.Transactions.AsNoTracking().Where(x => !x.IsDeleted &&
            (x.SellerIndustryId == industryId || x.BuyerIndustryId == industryId));
        if (string.Equals(request.Party, "Buyer", StringComparison.OrdinalIgnoreCase))
            query = query.Where(x => x.BuyerIndustryId == industryId);
        else if (string.Equals(request.Party, "Seller", StringComparison.OrdinalIgnoreCase))
            query = query.Where(x => x.SellerIndustryId == industryId);
        else if (!string.IsNullOrWhiteSpace(request.Party) &&
                 !string.Equals(request.Party, "All", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Party must be Buyer, Seller, or All.", nameof(request.Party));
        if (request.Status.HasValue) query = query.Where(x => x.Status == request.Status);
        if (request.FromDate.HasValue) query = query.Where(x => x.DeliveryDate >= request.FromDate);
        if (request.ToDate.HasValue) query = query.Where(x => x.DeliveryDate <= request.ToDate);
        if (request.FromDate > request.ToDate) throw new ArgumentException("FromDate cannot follow ToDate.");
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var p = $"%{request.SearchTerm.Trim()}%";
            query = query.Where(x => EF.Functions.ILike(x.TransactionNumber, p) ||
                EF.Functions.ILike(x.SellerIndustry.CompanyName, p) ||
                EF.Functions.ILike(x.BuyerIndustry.CompanyName, p));
        }
        query = request.SortBy?.Trim().ToLowerInvariant() switch
        {
            "amount" => request.SortDescending ? query.OrderByDescending(x => x.TotalAmount) : query.OrderBy(x => x.TotalAmount),
            "deliverydate" => request.SortDescending ? query.OrderByDescending(x => x.DeliveryDate) : query.OrderBy(x => x.DeliveryDate),
            "status" => request.SortDescending ? query.OrderByDescending(x => x.Status) : query.OrderBy(x => x.Status),
            _ => query.OrderByDescending(x => x.CreatedAt)
        };
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize).Select(x => new TransactionDto
            {
                Id=x.Id, TransactionNumber=x.TransactionNumber,
                ExchangeAgreementId=x.ExchangeAgreementId,
                AgreementNumber=x.ExchangeAgreement.AgreementNumber,
                SellerIndustryId=x.SellerIndustryId,
                SellerIndustryName=x.SellerIndustry.CompanyName,
                BuyerIndustryId=x.BuyerIndustryId,
                BuyerIndustryName=x.BuyerIndustry.CompanyName,
                Quantity=x.Quantity, PricePerUnit=x.PricePerUnit,
                TotalAmount=x.TotalAmount, DeliveryDate=x.DeliveryDate,
                Status=x.Status, CompletedDate=x.CompletedDate,
                CurrentUserParty=x.SellerIndustryId==industryId?"Seller":"Buyer"
            }).ToListAsync(cancellationToken);
        return new TransactionListResponseDto
        {
            Items=items, PageNumber=request.PageNumber, PageSize=request.PageSize,
            TotalRecords=total,
            TotalPages=total==0?0:(int)Math.Ceiling(total/(double)request.PageSize)
        };
    }

    public Task<TransactionDetailsDto> GetVisibleTransactionAsync(
        Guid transactionId,
        CancellationToken cancellationToken = default) =>
        BuildDetailsAsync(
            transactionId,
            CurrentIndustryId(),
            cancellationToken);

    public async Task<TransactionDetailsDto> RespondAsync(
        Guid transactionId,
        RespondToTransactionDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var industryId = CurrentIndustryId();
        var transaction = await FindVisibleAsync(
            transactionId,
            industryId,
            cancellationToken);
        var action = dto.Action?.Trim();
        if (string.Equals(action, "Confirm", StringComparison.OrdinalIgnoreCase))
        {
            if (transaction.Status != TransactionStatus.Created)
                throw new InvalidOperationException("Only a Created transaction can be confirmed.");
            if (transaction.SellerIndustryId != industryId)
                throw new UnauthorizedAccessException("Only the seller can confirm the transaction.");
            transaction.Status = TransactionStatus.Confirmed;
        }
        else if (string.Equals(action, "Cancel", StringComparison.OrdinalIgnoreCase))
        {
            if (transaction.Status is not (TransactionStatus.Created or TransactionStatus.Confirmed))
                throw new InvalidOperationException("Only Created or Confirmed transactions can be cancelled.");
            await ReconcileInventoryReservationAsync(
                transaction,
                0,
                cancellationToken);
            transaction.Status = TransactionStatus.Cancelled;
        }
        else throw new ArgumentException("Action must be Confirm or Cancel.", nameof(dto.Action));
        transaction.Remarks = MergeRemarks(transaction.Remarks, dto.Remarks);
        Touch(transaction);
        if (string.Equals(action, "Cancel", StringComparison.OrdinalIgnoreCase))
            await SaveWithConcurrencyHandlingAsync(cancellationToken);
        else
            await _db.SaveChangesAsync(cancellationToken);
        return await BuildDetailsAsync(
            transactionId,
            industryId,
            cancellationToken);
    }

    public async Task<ShipmentDto> UpdateTransportAsync(Guid transactionId,
        UpdateTransportInformationDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        ValidateTransport(dto);
        var industryId = CurrentIndustryId();
        var transaction = await FindVisibleAsync(
            transactionId,
            industryId,
            cancellationToken);
        if (transaction.SellerIndustryId != industryId)
            throw new UnauthorizedAccessException("Only the seller can update transport information.");
        if (transaction.Status is TransactionStatus.Completed or TransactionStatus.Cancelled)
            throw new InvalidOperationException("A terminal transaction cannot be modified.");
        Shipment shipment;
        if (dto.ShipmentId.HasValue)
        {
            shipment = await _db.Shipments.FirstOrDefaultAsync(x => x.Id == dto.ShipmentId &&
                x.TransactionId == transactionId && !x.IsDeleted,
                cancellationToken)
                ?? throw new KeyNotFoundException("Shipment was not found for this transaction.");
            ValidateShipmentTransition(shipment.Status, dto.Status);
            shipment.UpdatedAt = _clock.UtcNow;
            shipment.UpdatedByUserId = _currentUser.UserId;
        }
        else
        {
            shipment = new Shipment
            {
                Id=Guid.NewGuid(), TransactionId=transactionId,
                ShipmentNumber=CreateNumber("SHP"), CreatedAt=_clock.UtcNow,
                CreatedByUserId=_currentUser.UserId, IsDeleted=false
            };
            await _db.Shipments.AddAsync(shipment, cancellationToken);
        }
        shipment.TransporterName=dto.TransporterName.Trim();
        shipment.VehicleNumber=dto.VehicleNumber.Trim();
        shipment.DriverName=dto.DriverName.Trim();
        shipment.DriverPhone=dto.DriverPhone.Trim();
        shipment.Quantity=dto.Quantity;
        shipment.DispatchDateTime=dto.DispatchDateTime;
        shipment.EstimatedArrival=dto.EstimatedArrival;
        shipment.ActualArrival=dto.ActualArrival;
        shipment.CurrentLocation=Optional(dto.CurrentLocation);
        shipment.Status=dto.Status;
        shipment.TrackingUrl=Optional(dto.TrackingUrl);
        shipment.Remarks=Optional(dto.Remarks);
        if (dto.Status == ShipmentStatus.Dispatched && transaction.Status == TransactionStatus.Confirmed)
            transaction.Status = TransactionStatus.Dispatched;
        else if (dto.Status == ShipmentStatus.InTransit && transaction.Status == TransactionStatus.Dispatched)
            transaction.Status = TransactionStatus.InTransit;
        else if (dto.Status == ShipmentStatus.Delivered &&
                 transaction.Status is TransactionStatus.Dispatched or TransactionStatus.InTransit)
            transaction.Status = TransactionStatus.Delivered;
        Touch(transaction);
        await _db.SaveChangesAsync(cancellationToken);
        return MapShipment(shipment);
    }

    public async Task<TransactionDetailsDto> CompleteAsync(Guid transactionId,
        CompleteTransactionDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        var industryId = CurrentIndustryId();
        var transaction = await FindVisibleAsync(
            transactionId,
            industryId,
            cancellationToken);
        if (transaction.BuyerIndustryId != industryId)
            throw new UnauthorizedAccessException("Only the buyer can complete the transaction.");
        if (transaction.Status != TransactionStatus.Delivered)
            throw new InvalidOperationException("Only a Delivered transaction can be completed.");
        var shipments = await _db.Shipments
            .Where(x => x.TransactionId == transactionId && !x.IsDeleted)
            .ToListAsync(cancellationToken);
        if (shipments.Count == 0 || shipments.Any(x => x.Status is not (ShipmentStatus.Delivered or ShipmentStatus.Cancelled)))
            throw new InvalidOperationException("All active shipments must be delivered or cancelled before completion.");
        var delivered = shipments.Where(x => x.Status == ShipmentStatus.Delivered).Sum(x => x.Quantity);
        if (delivered <= 0 || delivered > transaction.Quantity)
            throw new InvalidOperationException("Delivered shipment quantity is invalid.");
        await ReconcileInventoryReservationAsync(
            transaction,
            delivered,
            cancellationToken);
        var paid = await GetNetPaidAmountAsync(
            transactionId,
            cancellationToken);
        if (paid < transaction.TotalAmount &&
            !transaction.PaymentTerms.Contains("delivery", StringComparison.OrdinalIgnoreCase) &&
            !transaction.PaymentTerms.Contains("net", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Required payment has not been completed.");
        if (dto.ActualArrival.HasValue)
            foreach (var shipment in shipments.Where(x => x.Status == ShipmentStatus.Delivered && !x.ActualArrival.HasValue))
                shipment.ActualArrival = dto.ActualArrival;
        transaction.Status=TransactionStatus.Completed;
        transaction.CompletedDate=DateOnly.FromDateTime(_clock.UtcNow);
        transaction.Remarks=MergeRemarks(transaction.Remarks,dto.Remarks);
        Touch(transaction);
        await SaveWithConcurrencyHandlingAsync(cancellationToken);
        return await BuildDetailsAsync(
            transactionId,
            industryId,
            cancellationToken);
    }

    private async Task SaveWithConcurrencyHandlingAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new InvalidOperationException(
                "Transaction, payment, inventory, or listing state changed concurrently. Refresh and retry.",
                exception);
        }
    }

    private async Task ReconcileInventoryReservationAsync(
        Transaction transaction,
        decimal deliveredQuantity,
        CancellationToken cancellationToken)
    {
        if (!transaction.InventoryReserved)
            return;

        var agreement = await _db.ExchangeAgreements
            .Include(item => item.ExchangeProposal)
                .ThenInclude(proposal => proposal.ExchangeMatch)
                    .ThenInclude(match => match.MarketplaceListing)
                        .ThenInclude(listing => listing.WasteInventory)
            .FirstOrDefaultAsync(
                item => item.Id == transaction.ExchangeAgreementId,
                cancellationToken)
            ?? throw new InvalidOperationException(
                "Transaction agreement or inventory could not be found.");
        var listing = agreement.ExchangeProposal.ExchangeMatch.MarketplaceListing;
        var inventory = listing.WasteInventory;
        if (listing.ReservedQuantity < transaction.Quantity ||
            inventory.ReservedQuantity < transaction.Quantity ||
            deliveredQuantity < 0 ||
            deliveredQuantity > transaction.Quantity ||
            inventory.Quantity < deliveredQuantity ||
            listing.AvailableQuantity < deliveredQuantity)
        {
            throw new InvalidOperationException(
                "Inventory reservation is inconsistent with this transaction.");
        }

        listing.ReservedQuantity -= transaction.Quantity;
        listing.AvailableQuantity -= deliveredQuantity;
        inventory.ReservedQuantity -= transaction.Quantity;
        inventory.Quantity -= deliveredQuantity;
        inventory.AvailableQuantity += transaction.Quantity - deliveredQuantity;
        listing.Status = listing.AvailableQuantity - listing.ReservedQuantity <= 0
            ? "Sold"
            : "Published";
        inventory.Status = inventory.AvailableQuantity <= 0
            ? "OutOfStock"
            : "Available";
        transaction.InventoryReserved = false;
    }

    public async Task<PaymentDto> AddPaymentAsync(
        Guid transactionId,
        CreatePaymentDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        Require(dto.PaymentReference, nameof(dto.PaymentReference));
        Require(dto.PaymentMethod, nameof(dto.PaymentMethod));
        Require(dto.PaymentType, nameof(dto.PaymentType));
        if (dto.Amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(dto.Amount));

        var industryId = CurrentIndustryId();
        var transaction = await FindVisibleAsync(
            transactionId,
            industryId,
            cancellationToken);
        var isRefund = dto.PaymentType.Trim().Equals(
            "Refund",
            StringComparison.OrdinalIgnoreCase);
        if (transaction.Status is TransactionStatus.Completed or TransactionStatus.Cancelled)
            throw new InvalidOperationException(
                "A terminal transaction cannot accept payments.");

        if (isRefund)
        {
            if (transaction.SellerIndustryId != industryId ||
                !IsOrganizationAdministrator())
            {
                throw new UnauthorizedAccessException(
                    "Only the seller's organization administrator can record a refund.");
            }
        }
        else if (transaction.BuyerIndustryId != industryId)
        {
            throw new UnauthorizedAccessException(
                "Only the buyer can record a payment.");
        }

        var paymentReference = dto.PaymentReference.Trim();
        if (await _db.Payments.AsNoTracking().AnyAsync(payment =>
                !payment.IsDeleted &&
                payment.PaymentReference == paymentReference,
                cancellationToken))
        {
            throw new InvalidOperationException(
                "Payment reference already exists.");
        }

        var now = _clock.UtcNow;
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            TransactionId = transactionId,
            PaymentReference = paymentReference,
            Amount = dto.Amount,
            PaymentDate = dto.PaymentDate,
            PaymentMethod = dto.PaymentMethod.Trim(),
            PaymentType = dto.PaymentType.Trim(),
            Status = PaymentStatus.Pending,
            Remarks = Optional(dto.Remarks),
            CreatedAt = now,
            CreatedByUserId = _currentUser.UserId,
            IsDeleted = false
        };
        await _db.Payments.AddAsync(payment, cancellationToken);
        Touch(transaction);
        try
        {
            await SaveWithConcurrencyHandlingAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            IsPaymentReferenceConflict(exception))
        {
            throw new InvalidOperationException(
                "Payment reference already exists.",
                exception);
        }

        return MapPayment(payment);
    }

    public async Task<PaymentDto> UpdatePaymentStatusAsync(
        Guid transactionId,
        Guid paymentId,
        UpdatePaymentStatusDto dto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (paymentId == Guid.Empty)
            throw new ArgumentException(
                "Payment identifier is required.",
                nameof(paymentId));
        if (!Enum.IsDefined(dto.Status))
            throw new ArgumentOutOfRangeException(nameof(dto.Status));
        if (!IsOrganizationAdministrator())
            throw new UnauthorizedAccessException(
                "Only an organization administrator can verify payment status.");

        var industryId = CurrentIndustryId();
        var transaction = await FindVisibleAsync(
            transactionId,
            industryId,
            cancellationToken);
        if (transaction.SellerIndustryId != industryId)
            throw new UnauthorizedAccessException(
                "Only the seller can verify payment status.");

        var payment = await _db.Payments.FirstOrDefaultAsync(item =>
                item.Id == paymentId &&
                item.TransactionId == transactionId &&
                !item.IsDeleted,
                cancellationToken)
            ?? throw new KeyNotFoundException(
                "Payment was not found for this transaction.");
        if (!CanTransitionPayment(payment, dto.Status))
            throw new InvalidOperationException(
                $"Payment cannot transition from {payment.Status} to {dto.Status}.");

        var isRefund = payment.PaymentType.Equals(
            "Refund",
            StringComparison.OrdinalIgnoreCase);
        if (dto.Status == PaymentStatus.Paid && !isRefund)
        {
            var paidAmount = await GetNetPaidAmountAsync(
                transactionId,
                cancellationToken);
            if (paidAmount + payment.Amount > transaction.TotalAmount)
                throw new InvalidOperationException(
                    "Verified payments cannot exceed the transaction total.");
        }
        else if (dto.Status == PaymentStatus.Refunded && isRefund)
        {
            var paidAmount = await GetNetPaidAmountAsync(
                transactionId,
                cancellationToken);
            if (payment.Amount > paidAmount)
                throw new InvalidOperationException(
                    "Refunds cannot exceed the currently paid amount.");
        }

        var now = _clock.UtcNow;
        payment.Status = dto.Status;
        payment.Remarks = MergeRemarks(payment.Remarks, dto.Remarks);
        payment.UpdatedAt = now;
        payment.UpdatedByUserId = _currentUser.UserId;
        Touch(transaction);
        await SaveWithConcurrencyHandlingAsync(cancellationToken);
        return MapPayment(payment);
    }

    private async Task<decimal> GetNetPaidAmountAsync(
        Guid transactionId,
        CancellationToken cancellationToken)
    {
        var paid = await _db.Payments.AsNoTracking()
            .Where(payment =>
                payment.TransactionId == transactionId &&
                !payment.IsDeleted &&
                payment.Status == PaymentStatus.Paid &&
                payment.PaymentType.ToLower() != "refund")
            .SumAsync(
                payment => (decimal?)payment.Amount,
                cancellationToken) ?? 0;
        var refunded = await _db.Payments.AsNoTracking()
            .Where(payment =>
                payment.TransactionId == transactionId &&
                !payment.IsDeleted &&
                payment.Status == PaymentStatus.Refunded &&
                payment.PaymentType.ToLower() == "refund")
            .SumAsync(
                payment => (decimal?)payment.Amount,
                cancellationToken) ?? 0;

        return paid - refunded;
    }

    private static bool CanTransitionPayment(
        Payment payment,
        PaymentStatus nextStatus)
    {
        var isRefund = payment.PaymentType.Equals(
            "Refund",
            StringComparison.OrdinalIgnoreCase);
        return payment.Status switch
        {
            PaymentStatus.Pending => nextStatus is
                PaymentStatus.Processing or
                PaymentStatus.Paid or
                PaymentStatus.Failed or
                PaymentStatus.Cancelled ||
                (isRefund && nextStatus == PaymentStatus.Refunded),
            PaymentStatus.Processing => nextStatus is
                PaymentStatus.Paid or
                PaymentStatus.Failed or
                PaymentStatus.Cancelled ||
                (isRefund && nextStatus == PaymentStatus.Refunded),
            PaymentStatus.Paid => nextStatus == PaymentStatus.Refunded && !isRefund,
            _ => false
        };
    }

    private bool IsOrganizationAdministrator() =>
        _currentUser.Role.Equals(
            backend.Modules.Identity.AuthRoles.OrganizationAdmin,
            StringComparison.OrdinalIgnoreCase) ||
        _currentUser.Role.Equals(
            backend.Modules.Identity.AuthRoles.IndustryAdmin,
            StringComparison.OrdinalIgnoreCase);

    private static bool IsPaymentReferenceConflict(
        DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_Payments_PaymentReference"
        };

    private async Task<Transaction> FindVisibleAsync(
        Guid id,
        Guid industryId,
        CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(
                "Transaction identifier is required.",
                nameof(id));
        }

        return await _db.Transactions
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                !x.IsDeleted &&
                (x.SellerIndustryId == industryId ||
                 x.BuyerIndustryId == industryId),
                cancellationToken)
            ?? throw new KeyNotFoundException(
                "Transaction was not found for the current industry.");
    }

    private async Task<TransactionDetailsDto> BuildDetailsAsync(
        Guid id,
        Guid industryId,
        CancellationToken cancellationToken)
    {
        var transaction = await _db.Transactions
            .AsNoTracking()
            .Where(x =>
                x.Id == id &&
                !x.IsDeleted &&
                (x.SellerIndustryId == industryId ||
                 x.BuyerIndustryId == industryId))
            .Select(x => new TransactionDetailsDto
            {
                Id = x.Id,
                TransactionNumber = x.TransactionNumber,
                ExchangeAgreementId = x.ExchangeAgreementId,
                AgreementNumber = x.ExchangeAgreement.AgreementNumber,
                SellerIndustryId = x.SellerIndustryId,
                SellerIndustryName = x.SellerIndustry.CompanyName,
                BuyerIndustryId = x.BuyerIndustryId,
                BuyerIndustryName = x.BuyerIndustry.CompanyName,
                Quantity = x.Quantity,
                PricePerUnit = x.PricePerUnit,
                TotalAmount = x.TotalAmount,
                DeliveryDate = x.DeliveryDate,
                Status = x.Status,
                CompletedDate = x.CompletedDate,
                CurrentUserParty = x.SellerIndustryId == industryId
                    ? "Seller"
                    : "Buyer",
                PaymentTerms = x.PaymentTerms,
                TransportResponsibility = x.TransportResponsibility,
                Remarks = x.Remarks
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException(
                "Transaction was not found for the current industry.");

        transaction.Payments = await _db.Payments
            .AsNoTracking()
            .Where(x =>
                x.TransactionId == id &&
                !x.IsDeleted)
            .OrderByDescending(x => x.PaymentDate)
            .Select(x => new PaymentDto
            {
                Id = x.Id,
                PaymentReference = x.PaymentReference,
                Amount = x.Amount,
                PaymentDate = x.PaymentDate,
                PaymentMethod = x.PaymentMethod,
                PaymentType = x.PaymentType,
                Status = x.Status,
                Remarks = x.Remarks
            })
            .ToListAsync(cancellationToken);

        transaction.Shipments = await _db.Shipments
            .AsNoTracking()
            .Where(x =>
                x.TransactionId == id &&
                !x.IsDeleted)
            .OrderByDescending(x => x.DispatchDateTime)
            .Select(x => new ShipmentDto
            {
                Id = x.Id,
                ShipmentNumber = x.ShipmentNumber,
                TransporterName = x.TransporterName,
                VehicleNumber = x.VehicleNumber,
                DriverName = x.DriverName,
                DriverPhone = x.DriverPhone,
                Quantity = x.Quantity,
                DispatchDateTime = x.DispatchDateTime,
                EstimatedArrival = x.EstimatedArrival,
                ActualArrival = x.ActualArrival,
                CurrentLocation = x.CurrentLocation,
                Status = x.Status,
                TrackingUrl = x.TrackingUrl,
                Remarks = x.Remarks
            })
            .ToListAsync(cancellationToken);

        transaction.Documents = await _db.TransactionDocuments
            .AsNoTracking()
            .Where(x =>
                x.TransactionId == id &&
                !x.IsDeleted)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new TransactionDocumentDto
            {
                Id = x.Id,
                DocumentNumber = x.DocumentNumber,
                DocumentName = x.DocumentName,
                DocumentType = x.DocumentType,
                FileUrl = $"/api/transactions/documents/{x.Id}/download",
                FileType = x.FileType,
                FileSize = x.FileSize,
                IssueDate = x.IssueDate,
                ExpiryDate = x.ExpiryDate,
                Status = x.Status,
                Remarks = x.Remarks
            })
            .ToListAsync(cancellationToken);

        transaction.PaidAmount = Math.Max(
            0,
            transaction.Payments
                .Where(payment =>
                    payment.Status == PaymentStatus.Paid &&
                    !payment.PaymentType.Equals(
                        "Refund",
                        StringComparison.OrdinalIgnoreCase))
                .Sum(payment => payment.Amount) -
            transaction.Payments
                .Where(payment =>
                    payment.Status == PaymentStatus.Refunded &&
                    payment.PaymentType.Equals(
                        "Refund",
                        StringComparison.OrdinalIgnoreCase))
                .Sum(payment => payment.Amount));

        transaction.OutstandingAmount = Math.Max(
            0,
            transaction.TotalAmount - transaction.PaidAmount);

        return transaction;
    }

    private void Touch(Transaction transaction)
    {
        transaction.UpdatedAt = _clock.UtcNow;
        transaction.UpdatedByUserId = _currentUser.UserId;
    }

    private async Task EnsureActiveIndustriesAsync(
        Guid sellerIndustryId,
        Guid buyerIndustryId,
        CancellationToken cancellationToken)
    {
        var industries = await _db.Industries
            .AsNoTracking()
            .Where(item =>
                (item.Id == sellerIndustryId || item.Id == buyerIndustryId) &&
                !item.IsDeleted)
            .Select(item => new { item.Id, item.Status })
            .ToListAsync(cancellationToken);

        if (industries.Any(item =>
            !item.Status.Equals("Active", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                "The seller and buyer industries must be active before transactions can begin.");
        }

        if (industries.Count != 2)
        {
            throw new KeyNotFoundException("A participating industry was not found.");
        }
    }

    private Guid CurrentIndustryId()
    {
        if (_currentUser.IsAuthenticated &&
            _currentUser.IndustryId is Guid industryId &&
            industryId != Guid.Empty)
        {
            return industryId;
        }

        throw new UnauthorizedAccessException(
            "Current user is not associated with an industry.");
    }

    private string CreateNumber(string prefix)
    {
        return
            $"{prefix}-{_clock.UtcNow:yyyyMMddHHmmssfff}-" +
            $"{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
    }

    private static string? Optional(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static string? MergeRemarks(
        string? existing,
        string? added)
    {
        if (string.IsNullOrWhiteSpace(added))
        {
            return existing;
        }

        return string.IsNullOrWhiteSpace(existing)
            ? added.Trim()
            : $"{existing}\n{added.Trim()}";
    }

    private static void Require(
        string? value,
        string propertyName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                $"{propertyName} is required.",
                propertyName);
        }
    }

    private static void ValidatePaging(
        int pageNumber,
        int pageSize)
    {
        if (pageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageNumber),
                "Page number must be at least 1.");
        }

        if (pageSize is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageSize),
                "Page size must be between 1 and 100.");
        }
    }

    private static void ValidateTransport(
        UpdateTransportInformationDto dto)
    {
        Require(dto.TransporterName, nameof(dto.TransporterName));
        Require(dto.VehicleNumber, nameof(dto.VehicleNumber));
        Require(dto.DriverName, nameof(dto.DriverName));
        Require(dto.DriverPhone, nameof(dto.DriverPhone));

        if (dto.Quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(dto.Quantity),
                "Shipment quantity must be greater than zero.");
        }

        if (dto.EstimatedArrival < dto.DispatchDateTime)
        {
            throw new ArgumentException(
                "Estimated arrival cannot precede dispatch.",
                nameof(dto.EstimatedArrival));
        }
    }

    private static void ValidateShipmentTransition(
        ShipmentStatus current,
        ShipmentStatus next)
    {
        var valid = current switch
        {
            ShipmentStatus.Planned =>
                next is ShipmentStatus.Planned or
                    ShipmentStatus.Ready or
                    ShipmentStatus.Cancelled,

            ShipmentStatus.Ready =>
                next is ShipmentStatus.Ready or
                    ShipmentStatus.Dispatched or
                    ShipmentStatus.Cancelled,

            ShipmentStatus.Dispatched =>
                next is ShipmentStatus.Dispatched or
                    ShipmentStatus.InTransit,

            ShipmentStatus.InTransit =>
                next is ShipmentStatus.InTransit or
                    ShipmentStatus.Delivered or
                    ShipmentStatus.Delayed,

            ShipmentStatus.Delayed =>
                next is ShipmentStatus.Delayed or
                    ShipmentStatus.InTransit or
                    ShipmentStatus.Delivered or
                    ShipmentStatus.Cancelled,

            _ => next == current
        };

        if (!valid)
        {
            throw new InvalidOperationException(
                $"Shipment transition from {current} to {next} " +
                "is not allowed.");
        }
    }

    private static ShipmentDto MapShipment(Shipment shipment)
    {
        return new ShipmentDto
        {
            Id = shipment.Id,
            ShipmentNumber = shipment.ShipmentNumber,
            TransporterName = shipment.TransporterName,
            VehicleNumber = shipment.VehicleNumber,
            DriverName = shipment.DriverName,
            DriverPhone = shipment.DriverPhone,
            Quantity = shipment.Quantity,
            DispatchDateTime = shipment.DispatchDateTime,
            EstimatedArrival = shipment.EstimatedArrival,
            ActualArrival = shipment.ActualArrival,
            CurrentLocation = shipment.CurrentLocation,
            Status = shipment.Status,
            TrackingUrl = shipment.TrackingUrl,
            Remarks = shipment.Remarks
        };
    }

    private static PaymentDto MapPayment(Payment payment)
    {
        return new PaymentDto
        {
            Id = payment.Id,
            PaymentReference = payment.PaymentReference,
            Amount = payment.Amount,
            PaymentDate = payment.PaymentDate,
            PaymentMethod = payment.PaymentMethod,
            PaymentType = payment.PaymentType,
            Status = payment.Status,
            Remarks = payment.Remarks
        };
    }
}
