namespace prjMeteoStyle.DTOs.Orders
{
    public class ShipmentDto
    {

        public string? Carrier { get; set; }

        public string? TrackingNo { get; set; }

        public string Status { get; set; } = null!;

        public DateTime? ShippedAt { get; set; }

        public DateTime? DeliveredAt { get; set; }

    }
}
