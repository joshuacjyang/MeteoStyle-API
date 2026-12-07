using prjMeteoStyle.DTOs.Products;

namespace prjMeteoStyle.Services.Themes
{
    public interface IThemesService
    {
        Task<List<ProductThemeDto>> GetAllThemesAsync();
    }
}
