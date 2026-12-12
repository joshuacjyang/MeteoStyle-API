namespace prjMeteoStyle.DTOs.Products
{
    public class ProductDetailDto
    {
        public long ProductId { get; set; }
        public string ProductName { get; set; } = null!;
        public decimal BasePrice { get; set; }
        public decimal? SalePrice { get; set; }

        public long BrandId { get; set; }
        public string BrandName { get; set; } = null!;
        public string CategoryName { get; set; } = null!;

        public int? MinTempC { get; set; }
        public int? MaxTempC { get; set; }
        public bool IsWaterResistant { get; set; }
        public string? LayerType { get; set; } 
        public decimal? ModelHeightCm { get; set; }
        public decimal? ModelWeightKg { get; set; }

        public string? ModelSizeWorn { get; set; }

        public string? ModelFitNote { get; set; }
        public string? Description { get; set; }

        public List<ProductSizeChartDto> SizeCharts { get; set; }= new List<ProductSizeChartDto>();

        public List<ProductVariantDto> Variants { get; set; } = new List<ProductVariantDto>();

        public List<ProductImageDto> Images { get; set; } = new List<ProductImageDto>();

        public List<ProductThemeDto> Themes { get; set; } = new List<ProductThemeDto>();

    }
}
