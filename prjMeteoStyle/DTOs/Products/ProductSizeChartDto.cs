namespace prjMeteoStyle.DTOs.Products
{
    public class ProductSizeChartDto
    {
        public long ChartId { get; set; }
        public string SizeLabel { get; set; } = null!;   // S、M、L
        public decimal LengthCm { get; set; }            // 衣長
        public decimal? ChestCm { get; set; }            // 胸寬
        public decimal? ShoulderCm { get; set; }         // 肩寬
        public decimal? WaistCm { get; set; }            // 腰圍
       
    }
}
