using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Community;
using prjMeteoStyle.Models;

namespace prjMeteoStyle.Services.Community
{
    public interface IStyleThemeService
    {
        Task<List<StyleThemeDto>> GetAllAsync(bool includeInactive);
        Task<StyleThemeDto?> GetByIdAsync(long id);
        Task<CommunityResult<StyleThemeDto>> CreateAsync(StyleThemeSaveDto dto);
        Task<CommunityResult> UpdateAsync(long id, StyleThemeSaveDto dto);
        Task<CommunityResult> DeleteAsync(long id);
    }

    public class StyleThemeService : IStyleThemeService
    {
        private readonly MeteoStyleContext _context;
        private readonly ActorGuard _guard;

        public StyleThemeService(MeteoStyleContext context, ActorGuard guard)
        {
            _context = context;
            _guard = guard;
        }

        public async Task<List<StyleThemeDto>> GetAllAsync(bool includeInactive)
        {
            return await _context.StyleThemes
                .AsNoTracking()
                .Where(t => includeInactive || t.IsActive)
                .OrderBy(t => t.SortOrder).ThenBy(t => t.ThemeId)
                .Select(t => ToDto(t))
                .ToListAsync();
        }

        public async Task<StyleThemeDto?> GetByIdAsync(long id)
        {
            return await _context.StyleThemes
                .AsNoTracking()
                .Where(t => t.ThemeId == id)
                .Select(t => ToDto(t))
                .SingleOrDefaultAsync();
        }

        public async Task<CommunityResult<StyleThemeDto>> CreateAsync(StyleThemeSaveDto dto)
        {
            var admin = await _guard.RequireActiveAdminAsync();
            if (!admin.IsSuccess) return CommunityResult<StyleThemeDto>.From(admin);

            if (await _context.StyleThemes.AnyAsync(t => t.ThemeCode == dto.ThemeCode))
                return CommunityResult<StyleThemeDto>.Fail(CommunityStatus.Conflict, "THEME_CODE_TAKEN", "主題代碼已存在");

            var theme = new StyleTheme();
            Apply(theme, dto);
            _context.StyleThemes.Add(theme);
            if (!await TrySaveAsync())
                return CommunityResult<StyleThemeDto>.Fail(CommunityStatus.Conflict, "THEME_CODE_TAKEN", "主題代碼已存在");
            return CommunityResult<StyleThemeDto>.Ok(ToDto(theme));
        }

        public async Task<CommunityResult> UpdateAsync(long id, StyleThemeSaveDto dto)
        {
            var admin = await _guard.RequireActiveAdminAsync();
            if (!admin.IsSuccess) return admin;

            var theme = await _context.StyleThemes.FindAsync(id);
            if (theme == null)
                return CommunityResult.Fail(CommunityStatus.NotFound, "NOT_FOUND", "找不到主題");

            if (await _context.StyleThemes.AnyAsync(t => t.ThemeCode == dto.ThemeCode && t.ThemeId != id))
                return CommunityResult.Fail(CommunityStatus.Conflict, "THEME_CODE_TAKEN", "主題代碼已存在");

            Apply(theme, dto);
            if (!await TrySaveAsync())
                return CommunityResult.Fail(CommunityStatus.Conflict, "THEME_CODE_TAKEN", "主題代碼已存在");
            return CommunityResult.Ok();
        }

        // 先查重複只擋得住一般情況；兩位管理員同時存同一個代碼時，由唯一索引擋下，回 false
        private async Task<bool> TrySaveAsync()
        {
            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && (sql.Number == 2601 || sql.Number == 2627))
            {
                return false;
            }
        }

        public async Task<CommunityResult> DeleteAsync(long id)
        {
            var admin = await _guard.RequireActiveAdminAsync();
            if (!admin.IsSuccess) return admin;

            var theme = await _context.StyleThemes.FindAsync(id);
            if (theme == null)
                return CommunityResult.Fail(CommunityStatus.NotFound, "NOT_FOUND", "找不到主題");

            // 主題被貼文、商品、測驗、推薦用到時不能刪，改用 IsActive = false 停用
            var inUse = await _context.StyleThemes
                .Where(t => t.ThemeId == id)
                .AnyAsync(t => t.OutfitPosts.Any() || t.Products.Any() || t.OutfitRecommendations.Any()
                               || t.StyleQuizOptions.Any() || t.StyleQuizResults.Any() || t.StyleQuizResultScores.Any());
            if (inUse)
                return CommunityResult.Fail(CommunityStatus.Conflict, "THEME_IN_USE", "此主題已有資料使用，請改成停用");

            _context.StyleThemes.Remove(theme);
            await _context.SaveChangesAsync();
            return CommunityResult.Ok();
        }

        private static void Apply(StyleTheme theme, StyleThemeSaveDto dto)
        {
            theme.ThemeCode = dto.ThemeCode;
            theme.ThemeName = dto.ThemeName.Trim();
            theme.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
            theme.AccentColor = dto.AccentColor;
            theme.CoverImageUrl = string.IsNullOrWhiteSpace(dto.CoverImageUrl) ? null : dto.CoverImageUrl.Trim();
            theme.SortOrder = dto.SortOrder;
            theme.IsActive = dto.IsActive;
        }

        private static StyleThemeDto ToDto(StyleTheme t) => new()
        {
            ThemeId = t.ThemeId,
            ThemeCode = t.ThemeCode,
            ThemeName = t.ThemeName,
            Description = t.Description,
            AccentColor = t.AccentColor,
            CoverImageUrl = t.CoverImageUrl,
            SortOrder = t.SortOrder,
            IsActive = t.IsActive
        };
    }
}
