using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.Products
{
    public class ProductSizeChartCreateDto
    {
        [Required]
        public long ProductId { get; set; }
        [Required]
        [StringLength(10)]
        public string SizeLabel { get; set; } = null!;
        [Range(0.1, 999)]
        [Required]
        public decimal LengthCm { get; set; }
        [Range(0.1, 999)]
        public decimal? ChestCm { get; set; }
        [Range(0.1, 999)]
        public decimal? ShoulderCm { get; set; }
        [Range(0.1, 999)]
        public decimal? WaistCm { get; set; }
    }
}
