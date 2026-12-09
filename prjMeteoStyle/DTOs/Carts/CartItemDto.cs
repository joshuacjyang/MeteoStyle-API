namespace prjMeteoStyle.DTOs.Carts
{
    public class CartItemDto
    {
        public long ProductId { get; set; }

        public string ProductName { get; set; }="";

        public string BrandName { get; set; } = "";

        public long VariantId { get; set; }

        public string? ProductImageUrl { get; set; }

        public string Size { get; set; } = null!;

        public string Color { get; set; } = null!;

        public decimal UnitPrice { get; set; }

        public int Quantity { get; set; }

        public int StockQuantity { get; set; }

        public  bool IsAvailable { get; set; }


    }
}
