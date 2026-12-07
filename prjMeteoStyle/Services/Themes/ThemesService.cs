using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Products;

namespace prjMeteoStyle.Services.Themes
{
    public class ThemesService : IThemesService
    {
        private readonly MeteoStyleContext _context;
        public ThemesService(MeteoStyleContext context)
        {
            _context = context;
        }
        public async Task<List<ProductThemeDto>> GetAllThemesAsync()
        {
            var themes = await _context.StyleThemes.Where(s => s.IsActive == true)
                .OrderBy(s => s.SortOrder)
                .Select(t => new ProductThemeDto
                {
                    ThemeId = t.ThemeId,
                    ThemeCode = t.ThemeCode,
                    ThemeName = t.ThemeName,
                    AccentColor = t.AccentColor
                })
                .ToListAsync();
            return themes;
        }
    }
}
