using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.Categories
{
    public class CategoryUpdateDto
    {
        [Required]
        [StringLength(50)]
        public string CategoryName { get; set; } = "";

        public int SortOrder { get; set; }

        public bool IsActive { get; set; } = true;
        [Required]
        [StringLength(20)]
        public string CategoryCode { get; set; } = "";
        public long? ParentCategoryId { get; set; }
    }
}
