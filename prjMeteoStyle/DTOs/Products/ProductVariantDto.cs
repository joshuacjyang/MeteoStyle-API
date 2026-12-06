namespace prjMeteoStyle.DTOs.Products
{
    public class ProductVariantDto
    {
        public long VariantId { get; set; }
        public string Sku { get; set; } = null!;

        public string Color { get; set; } = null!;

        public string Size { get; set; } = null!;

        public int StockQuantity { get; set; }
    }
}
