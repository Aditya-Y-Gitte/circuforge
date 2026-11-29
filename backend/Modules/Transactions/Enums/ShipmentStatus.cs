namespace backend.Enums;

/// <summary>
/// Shipment execution lifecycle.
/// </summary>
public enum ShipmentStatus
{
    Planned = 1,

    Ready = 2,

    Dispatched = 3,

    InTransit = 4,

    Delivered = 5,

    Delayed = 6,

    Cancelled = 7
}
