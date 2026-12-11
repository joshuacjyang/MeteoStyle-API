namespace prjMeteoStyle.DTOs.Orders
{
    public class OrderDetailDto
    {
        public List<OrderItemDto> Items { get; set; } = new List<OrderItemDto>();
        public PaymentDto? Payment { get; set; }
        public ShipmentDto? Shipment { get; set; }
        public List<OrderStatusLogDto> History { get; set; } = new List<OrderStatusLogDto>();

        public long OrderId { get; set; }
        public string Status { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public DateTime? PaymentDeadline { get; set; }
        public decimal TotalAmount { get; set; }

        public decimal Subtotal { get; set; }

        public string RecipientName { get; set; } = "";

        public string RecipientPhone { get; set; } = "";
        public string ShippingAddress { get; set; } = "";
        public string? ShippingMethod { get; set; }


    }
}
