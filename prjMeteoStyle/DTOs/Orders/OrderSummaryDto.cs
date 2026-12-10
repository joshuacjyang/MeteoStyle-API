namespace prjMeteoStyle.DTOs.Orders
{
    public class OrderSummaryDto
    {
        public long OrderId { get; set; }

        public string Status { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public int TotalQuantity { get; set; }
        public decimal TotalAmount { get; set; }
        public DateTime? PaymentDeadline { get; set; }
    }
}
