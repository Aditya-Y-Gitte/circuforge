using backend.Data;
using backend.DTOs.Government.WasteMonitoring;
using backend.Enums;
using Microsoft.EntityFrameworkCore;

namespace backend.Services.Government;

public sealed class WasteMonitoringService : IWasteMonitoringService
{
    private readonly ApplicationDbContext _db;
    private readonly IGovernmentAccessGuard _guard;

    public WasteMonitoringService(ApplicationDbContext db, IGovernmentAccessGuard guard)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _guard = guard ?? throw new ArgumentNullException(nameof(guard));
    }

    public async Task<WasteMonitoringResponseDto> GetWasteMonitoringAsync(WasteMonitoringFilterDto filter)
    {
        _guard.RequireGovernmentUser();
        filter ??= new WasteMonitoringFilterDto();
        var shipments = _db.Shipments.AsNoTracking().Where(x => !x.IsDeleted);
        if (!string.IsNullOrWhiteSpace(filter.Status) && Enum.TryParse<ShipmentStatus>(filter.Status, true, out var status))
            shipments = shipments.Where(x => x.Status == status);

        var movements = shipments.Select(x => new
        {
            Shipment = x,
            Transaction = x.Transaction,
            Match = x.Transaction.ExchangeAgreement.ExchangeProposal.ExchangeMatch,
            Listing = x.Transaction.ExchangeAgreement.ExchangeProposal.ExchangeMatch.MarketplaceListing,
            Inventory = x.Transaction.ExchangeAgreement.ExchangeProposal.ExchangeMatch.MarketplaceListing.WasteInventory
        });

        if (!string.IsNullOrWhiteSpace(filter.SearchText))
        {
            var s = $"%{filter.SearchText.Trim()}%";
            movements = movements.Where(x => EF.Functions.ILike(x.Transaction.TransactionNumber, s) ||
                                              EF.Functions.ILike(x.Inventory.WasteType.Name, s) ||
                                              EF.Functions.ILike(x.Transaction.SellerIndustry.CompanyName, s) ||
                                              EF.Functions.ILike(x.Transaction.BuyerIndustry.CompanyName, s));
        }
        if (!string.IsNullOrWhiteSpace(filter.WasteType))
            movements = movements.Where(x => EF.Functions.ILike(x.Inventory.WasteType.Name, filter.WasteType.Trim()));
        if (!string.IsNullOrWhiteSpace(filter.Sector))
            movements = movements.Where(x => EF.Functions.ILike(x.Transaction.SellerIndustry.Sector.Name, filter.Sector.Trim()));
        if (!string.IsNullOrWhiteSpace(filter.SourceState))
        {
            var sourceState = filter.SourceState.Trim();
            movements = movements.Where(x =>
                x.Inventory.Plant.Location != null &&
                EF.Functions.ILike(x.Inventory.Plant.Location.State, sourceState));
        }

        var movementRows = await movements.OrderByDescending(x => x.Shipment.DispatchDateTime)
            .Select(x => new WasteMovementDto
            {
                Id = x.Shipment.Id,
                TransactionNumber = x.Transaction.TransactionNumber,
                MaterialName = x.Inventory.WasteType.Name + " (" + (x.Inventory.Unit.Symbol ?? x.Inventory.Unit.Code) + ")",
                SectorName = x.Transaction.SellerIndustry.Sector.Name,
                SourceIndustry = x.Transaction.SellerIndustry.CompanyName,
                SourceState = x.Inventory.Plant.Location == null
                    ? "Unspecified"
                    : x.Inventory.Plant.Location.State,
                DestinationIndustry = x.Transaction.BuyerIndustry.CompanyName,
                DestinationState = x.Transaction.BuyerIndustry.Plants
                    .Where(p => !p.IsDeleted && p.Location != null)
                    .OrderByDescending(p => p.IsPrimary)
                    .Select(p => p.Location!.State)
                    .FirstOrDefault() ?? "Unspecified",
                Quantity = x.Shipment.Quantity,
                DistanceKm = x.Match.DistanceKm,
                MovementDate = x.Shipment.DispatchDateTime,
                Status = x.Shipment.Status.ToString(),
                TransporterName = x.Shipment.TransporterName,
                VehicleNumber = x.Shipment.VehicleNumber
            }).ToListAsync();

        var totalGenerated = await _db.WasteInventories.AsNoTracking().Where(x => !x.IsDeleted).SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        var completedQuantity = await _db.Transactions.AsNoTracking().Where(x => !x.IsDeleted && x.Status == TransactionStatus.Completed).SumAsync(x => (decimal?)x.Quantity) ?? 0m;
        var activeStatuses = new[] { ShipmentStatus.Ready, ShipmentStatus.Dispatched, ShipmentStatus.InTransit, ShipmentStatus.Delayed };

        var response = new WasteMonitoringResponseDto
        {
            Metrics = new WasteMonitoringMetricsDto
            {
                TotalWasteGenerated = totalGenerated,
                TotalWasteExchanged = completedQuantity,
                TotalWasteRecovered = completedQuantity,
                ActiveMovements = await _db.Shipments.AsNoTracking().CountAsync(x => !x.IsDeleted && activeStatuses.Contains(x.Status))
            },
            WasteMovements = movementRows
        };

        response.TopRoutes = movementRows.GroupBy(x => new { x.MaterialName, x.SourceState, x.DestinationState })
            .Select(g => new WasteRouteDto
            {
                MaterialName = g.Key.MaterialName,
                SourceState = g.Key.SourceState,
                DestinationState = g.Key.DestinationState,
                Quantity = g.Sum(x => x.Quantity),
                ProgressPercentage = completedQuantity == 0 ? 0 : Math.Round(g.Sum(x => x.Quantity) * 100m / completedQuantity, 2)
            }).OrderByDescending(x => x.Quantity).Take(10).ToList();

        response.SectorAnalytics = await _db.WasteInventories.AsNoTracking().Where(x => !x.IsDeleted)
            .GroupBy(x => x.Plant.Industry.Sector.Name)
            .Select(g => new WasteSectorAnalyticsDto { SectorName = g.Key, QuantityGenerated = g.Sum(x => x.Quantity) })
            .OrderByDescending(x => x.QuantityGenerated).ToListAsync();

        var total = totalGenerated;
        var distribution = await _db.WasteInventories.AsNoTracking().Where(x => !x.IsDeleted)
            .GroupBy(x => x.WasteType.Name)
            .Select(g => new { Name = g.Key, Quantity = g.Sum(x => x.Quantity) }).ToListAsync();
        response.WasteDistribution = distribution.Select(x => new WasteDistributionDto
        {
            WasteType = x.Name,
            Percentage = total == 0 ? 0 : Math.Round(x.Quantity * 100m / total, 2)
        }).OrderByDescending(x => x.Percentage).ToList();
        return response;
    }

    public async Task<WasteMovementDetailsDto?> GetMovementDetailsAsync(Guid movementId)
    {
        _guard.RequireGovernmentUser();
        if (movementId == Guid.Empty) throw new ArgumentException("Movement Id is required.", nameof(movementId));
        return await _db.Shipments.AsNoTracking().Where(x => !x.IsDeleted && x.Id == movementId)
            .Select(x => new WasteMovementDetailsDto
            {
                Id = x.Id,
                TransactionNumber = x.Transaction.TransactionNumber,
                MaterialName = x.Transaction.ExchangeAgreement.ExchangeProposal.ExchangeMatch
                    .MarketplaceListing.WasteInventory.WasteType.Name + " (" +
                    (x.Transaction.ExchangeAgreement.ExchangeProposal.ExchangeMatch.MarketplaceListing.WasteInventory.Unit.Symbol ??
                     x.Transaction.ExchangeAgreement.ExchangeProposal.ExchangeMatch.MarketplaceListing.WasteInventory.Unit.Code) + ")",
                SourceIndustry = x.Transaction.SellerIndustry.CompanyName,
                SourceState = x.Transaction.ExchangeAgreement.ExchangeProposal
                    .ExchangeMatch.MarketplaceListing.WasteInventory.Plant.Location == null
                    ? "Unspecified"
                    : x.Transaction.ExchangeAgreement.ExchangeProposal
                        .ExchangeMatch.MarketplaceListing.WasteInventory.Plant.Location!.State,
                DestinationIndustry = x.Transaction.BuyerIndustry.CompanyName,
                DestinationState = x.Transaction.BuyerIndustry.Plants
                    .Where(p => !p.IsDeleted && p.Location != null)
                    .OrderByDescending(p => p.IsPrimary)
                    .Select(p => p.Location!.State)
                    .FirstOrDefault() ?? "Unspecified",
                Quantity = x.Quantity,
                DistanceKm = x.Transaction.ExchangeAgreement.ExchangeProposal.ExchangeMatch.DistanceKm,
                MovementDate = x.DispatchDateTime,
                Status = x.Status.ToString(),
                TransporterName = x.TransporterName,
                VehicleNumber = x.VehicleNumber
            }).FirstOrDefaultAsync();
    }
}
