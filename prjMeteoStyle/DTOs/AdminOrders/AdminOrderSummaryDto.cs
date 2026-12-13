namespace prjMeteoStyle.DTOs.AdminOrders
{
    // 員工後台訂單列表的一列：比會員的列表多了「誰買的」「出貨到哪一步」
    public class AdminOrderSummaryDto
    {
        public long OrderId { get; set; }
        public string Status { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public decimal TotalAmount { get; set; }
        public int TotalQuantity { get; set; }

        // 會員（下單的人）和收件人（可能不是同一個人）
        public long MemberId { get; set; }
        public string MemberName { get; set; } = "";
        public string RecipientName { get; set; } = "";
        public string? ShippingMethod { get; set; }

        // 還沒出貨就是 null；出貨後是 SHIPPED / DELIVERED
        public string? ShipmentStatus { get; set; }
    }
}
