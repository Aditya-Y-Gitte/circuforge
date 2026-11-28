using backend.Enums;

namespace backend.DTOs.Shipments;

/// <summary>Represents shipment and tracking information.</summary>
public class ShipmentDto
{
    public Guid Id { get; set; }
    public string ShipmentNumber { get; set; } = string.Empty;
    public string TransporterName { get; set; } = string.Empty;
    public string VehicleNumber { get; set; } = string.Empty;
    public string DriverName { get; set; } = string.Empty;
    public string DriverPhone { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public DateTime DispatchDateTime { get; set; }
    public DateTime EstimatedArrival { get; set; }
    public DateTime? ActualArrival { get; set; }
    public string? CurrentLocation { get; set; }
    public ShipmentStatus Status { get; set; }
    public string? TrackingUrl { get; set; }
    public string? Remarks { get; set; }
}
