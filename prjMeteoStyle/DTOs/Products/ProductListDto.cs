namespace prjMeteoStyle.DTOs.Products
{
    public class ProductListDto
    {
        public long ProductId { get; set; }
        public string ProductName { get; set; } = null!;
        public decimal BasePrice { get; set; }
        public decimal? SalePrice { get; set; }
        public string? ProductImageUrl { get; set; }

        public string BrandName { get; set; } = null!;
        public string CategoryName { get; set; } = null!;

        public int? MinTempC { get; set; }
        public int? MaxTempC { get; set; }
    }
}
