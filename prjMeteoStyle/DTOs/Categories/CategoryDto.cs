namespace prjMeteoStyle.DTOs.Categories
{
    public class CategoryDto
    {
        public long CategoryId { get; set; }

        public long? ParentCategoryId { get; set; }

        public string CategoryName { get; set; } = null!;

        public int SortOrder { get; set; }

        public bool IsActive { get; set; }

        public string CategoryCode { get; set; } = null!;
    }
}
