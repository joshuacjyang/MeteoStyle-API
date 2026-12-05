namespace prjMeteoStyle.DTOs.Products
{
    public class ProductThemeDto
    {
        public long ThemeId { get; set; }
        public string ThemeCode { get; set; } = null!;

        public string ThemeName { get; set; } = null!;

        public string AccentColor { get; set; } = null!;
    }
}
