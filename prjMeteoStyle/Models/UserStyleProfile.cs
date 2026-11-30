using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class UserStyleProfile
{
    public long ProfileId { get; set; }

    public long UserId { get; set; }

    public decimal? HeightCm { get; set; }

    public decimal? WeightKg { get; set; }

    public string? FitPreference { get; set; }

    public int? ColdSensitivity { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<OutfitRecommendation> OutfitRecommendations { get; set; } = new List<OutfitRecommendation>();

    public virtual ICollection<StyleQuizResult> StyleQuizResults { get; set; } = new List<StyleQuizResult>();

    public virtual User User { get; set; } = null!;
}
