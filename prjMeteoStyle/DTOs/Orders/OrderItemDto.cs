namespace prjMeteoStyle.DTOs.Orders
{
    public class OrderItemDto
    {
        public long ProductId { get; set; }

        public long VariantId  { get; set; }

        public string ItemName { get; set; } = "";
        public string Color { get; set; } = "";

        public string Size { get; set; } = "";

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }
    }
}
