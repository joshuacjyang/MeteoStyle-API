namespace prjMeteoStyle.DTOs.Brands
{
    public class BrandDto
    {
        public long BrandId { get; set; }
        public string BrandName { get; set; } = "";
        public string? Description { get; set; }

        public bool IsActive { get; set; }


    }
}
