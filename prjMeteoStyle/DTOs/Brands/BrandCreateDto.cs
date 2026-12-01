using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.Brands
{
    public class BrandCreateDto
    {
        [Required]
        [StringLength(100)]
        public string BrandName { get; set; } = "";

        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;
    }
}

