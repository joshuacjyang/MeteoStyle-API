using Microsoft.AspNetCore.Mvc;
using prjMeteoStyle.DTOs.Community;
using prjMeteoStyle.Services.Community;

namespace prjMeteoStyle.Controllers
{
    // 前台：風格主題（不用登入）
    [CommunityIdentity]
    [Route("api/style-themes")]
    [ApiController]
    public class StyleThemesController : ControllerBase
    {
        private readonly IStyleThemeService _themeService;

        public StyleThemesController(IStyleThemeService themeService)
        {
            _themeService = themeService;
        }

        // 只回啟用中的主題，依 sort_order 排序
        [HttpGet]
        public async Task<ActionResult<List<StyleThemeDto>>> GetThemes()
        {
            return await _themeService.GetAllAsync(includeInactive: false);
        }
    }

    // 後台：風格主題管理
    [CommunityIdentity]
    [Route("api/admin/style-themes")]
    [ApiController]
    public class AdminStyleThemesController : ControllerBase
    {
        private readonly IStyleThemeService _themeService;
        private readonly ActorGuard _guard;

        public AdminStyleThemesController(IStyleThemeService themeService, ActorGuard guard)
        {
            _themeService = themeService;
            _guard = guard;
        }

        // 含停用的主題
        [HttpGet]
        public async Task<IActionResult> GetThemes()
        {
            var admin = await _guard.RequireActiveAdminAsync();
            if (!admin.IsSuccess) return this.ToError(admin);
            return Ok(await _themeService.GetAllAsync(includeInactive: true));
        }

        [HttpGet("{id:long}")]
        public async Task<IActionResult> GetTheme(long id)
        {
            var admin = await _guard.RequireActiveAdminAsync();
            if (!admin.IsSuccess) return this.ToError(admin);

            var theme = await _themeService.GetByIdAsync(id);
            if (theme == null) return NotFound(new { error = new { code = "NOT_FOUND", message = "找不到主題" } });
            return Ok(theme);
        }

        [HttpPost]
        public async Task<IActionResult> CreateTheme(StyleThemeSaveDto dto)
        {
            var result = await _themeService.CreateAsync(dto);
            if (!result.IsSuccess) return this.ToError(result);
            return CreatedAtAction(nameof(GetTheme), new { id = result.Value!.ThemeId }, result.Value);
        }

        [HttpPut("{id:long}")]
        public async Task<IActionResult> UpdateTheme(long id, StyleThemeSaveDto dto)
        {
            return this.ToNoContent(await _themeService.UpdateAsync(id, dto));
        }

        // 已被使用的主題不能刪（回 409），請改成停用
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> DeleteTheme(long id)
        {
            return this.ToNoContent(await _themeService.DeleteAsync(id));
        }
    }
}
