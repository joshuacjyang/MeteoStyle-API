using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class StyleTheme
{
    public long ThemeId { get; set; }

    public string ThemeCode { get; set; } = null!;

    public string ThemeName { get; set; } = null!;

    public string? Description { get; set; }

    public string AccentColor { get; set; } = null!;

    public string? CoverImageUrl { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<OutfitPost> OutfitPosts { get; set; } = new List<OutfitPost>();

    public virtual ICollection<OutfitRecommendation> OutfitRecommendations { get; set; } = new List<OutfitRecommendation>();

    public virtual ICollection<StyleQuizOption> StyleQuizOptions { get; set; } = new List<StyleQuizOption>();

    public virtual ICollection<StyleQuizResultScore> StyleQuizResultScores { get; set; } = new List<StyleQuizResultScore>();

    public virtual ICollection<StyleQuizResult> StyleQuizResults { get; set; } = new List<StyleQuizResult>();

    public virtual ICollection<Product> Products { get; set; } = new List<Product>();
}
