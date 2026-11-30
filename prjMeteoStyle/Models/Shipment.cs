using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class Shipment
{
    public long ShipmentId { get; set; }

    public long OrderId { get; set; }

    public string? Carrier { get; set; }

    public string? TrackingNo { get; set; }

    public string Status { get; set; } = null!;

    public DateTime? ShippedAt { get; set; }

    public DateTime? DeliveredAt { get; set; }

    public virtual Order Order { get; set; } = null!;
}
