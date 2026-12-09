namespace prjMeteoStyle.DTOs.Products
{
    public class ProductImageDto
    {
        public long ImageId { get; set; }
        public string ImageUrl { get; set; } = null!;
        public bool IsPrimary { get; set; }
        public int SortOrder { get; set; }
        public long? VariantId { get; set; }

    }
}
