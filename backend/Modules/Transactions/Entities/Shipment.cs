using backend.Models.Common;
using backend.Enums;


namespace backend.Models.Transactions;

/// <summary>
/// Represents physical movement of material.
///
/// Tracks:
///
/// - Logistics Provider
/// - Vehicle
/// - Driver
/// - Route
/// - Current Location
/// - ETA
///
/// One transaction may contain
/// multiple shipments.
/// </summary>
public class Shipment : AuditableEntity
{
    /// <summary>
    /// Related transaction.
    /// </summary>
    public Guid TransactionId { get; set; }

    /// <summary>
    /// Transaction navigation.
    /// </summary>
    public Transaction Transaction { get; set; }
        = null!;

    /// <summary>
    /// Shipment number.
    ///
    /// Example:
    /// SHP-2026-000321
    /// </summary>
    public string ShipmentNumber { get; set; }
        = string.Empty;

    /// <summary>
    /// Logistics provider.
    /// </summary>
    public string TransporterName { get; set; }
        = string.Empty;

    /// <summary>
    /// Vehicle registration number.
    /// </summary>
    public string VehicleNumber { get; set; }
        = string.Empty;

    /// <summary>
    /// Driver name.
    /// </summary>
    public string DriverName { get; set; }
        = string.Empty;

    /// <summary>
    /// Driver contact.
    /// </summary>
    public string DriverPhone { get; set; }
        = string.Empty;

    /// <summary>
    /// Shipment quantity.
    /// </summary>
    public decimal Quantity { get; set; }

    /// <summary>
    /// Dispatch timestamp.
    /// </summary>
    public DateTime DispatchDateTime { get; set; }

    /// <summary>
    /// Estimated arrival timestamp.
    /// </summary>
    public DateTime EstimatedArrival { get; set; }

    /// <summary>
    /// Actual arrival timestamp.
    /// </summary>
    public DateTime? ActualArrival { get; set; }

    /// <summary>
    /// Current GPS/location description.
    /// </summary>
    public string? CurrentLocation { get; set; }

    /// <summary>
    /// Shipment state.
    ///
    /// Planned
    /// Ready
    /// Dispatched
    /// InTransit
    /// Delivered
    /// Delayed
    /// Cancelled
    /// </summary>
    public ShipmentStatus Status { get; set; }
        = ShipmentStatus.Planned;

    /// <summary>
    /// Tracking URL supplied by logistics partner.
    /// </summary>
    public string? TrackingUrl { get; set; }

    /// <summary>
    /// Additional notes.
    /// </summary>
    public string? Remarks { get; set; }
}
