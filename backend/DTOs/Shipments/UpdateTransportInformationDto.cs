using backend.Enums;

namespace backend.DTOs.Shipments;

/// <summary>Creates or updates transport information for a seller-owned transaction.</summary>
public class UpdateTransportInformationDto
{
    /// <summary>Gets or sets an existing shipment ID. Null creates a shipment.</summary>
    public Guid? ShipmentId { get; set; }
    public string TransporterName { get; set; } = string.Empty;
    public string VehicleNumber { get; set; } = string.Empty;
    public string DriverName { get; set; } = string.Empty;
    public string DriverPhone { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public DateTime DispatchDateTime { get; set; }
    public DateTime EstimatedArrival { get; set; }
    public DateTime? ActualArrival { get; set; }
    public string? CurrentLocation { get; set; }
    public ShipmentStatus Status { get; set; } = ShipmentStatus.Planned;
    public string? TrackingUrl { get; set; }
    public string? Remarks { get; set; }
}
