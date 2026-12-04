using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.Products
{
    public class ProductThemesUpdateDto
    {
        [Required]
        public List<long> ThemeIds { get; set; } = new();
    }
}
