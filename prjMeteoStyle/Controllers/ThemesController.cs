using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.DTOs.Products;
using prjMeteoStyle.Services.Themes;

namespace prjMeteoStyle.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ThemesController : ControllerBase
    {
        private readonly IThemesService _themesService;
        public ThemesController(IThemesService themesService)
        {
            _themesService = themesService;
        }

        [HttpGet]
        public async Task<ActionResult<List<ProductThemeDto>>> GetAllThemes()
        {
            var themes = await _themesService.GetAllThemesAsync();
            return Ok(themes);
        }
    }
}
