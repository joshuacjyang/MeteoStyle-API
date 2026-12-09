using System.ComponentModel.DataAnnotations;

namespace prjMeteoStyle.DTOs.Community
{
    // 回傳給前台與後台的風格主題
    public class StyleThemeDto
    {
        public long ThemeId { get; set; }
        public string ThemeCode { get; set; } = "";
        public string ThemeName { get; set; } = "";
        public string? Description { get; set; }
        public string AccentColor { get; set; } = "";
        public string? CoverImageUrl { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
    }

    // 後台新增／修改主題（兩者欄位相同）
    public class StyleThemeSaveDto
    {
        // 資料庫 CHECK：只能是大寫英文、數字、底線
        [Required]
        [StringLength(40)]
        [RegularExpression("^[A-Z0-9_]+$", ErrorMessage = "主題代碼只能用大寫英文、數字和底線")]
        public string ThemeCode { get; set; } = "";

        [Required]
        [StringLength(40)]
        public string ThemeName { get; set; } = "";

        [StringLength(200)]
        public string? Description { get; set; }

        // 資料庫 CHECK：# 加 6 位十六進位
        [Required]
        [RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "主題色要是 #RRGGBB 格式")]
        public string AccentColor { get; set; } = "";

        [StringLength(500)]
        public string? CoverImageUrl { get; set; }

        public int SortOrder { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
