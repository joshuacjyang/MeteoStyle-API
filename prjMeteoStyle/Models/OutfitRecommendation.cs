using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class OutfitRecommendation
{
    public long RecommendationId { get; set; }

    public long UserId { get; set; }

    public long ForecastId { get; set; }

    public long? ProfileId { get; set; }

    public long? ResultId { get; set; }

    public long? AppliedThemeId { get; set; }

    public decimal EffectiveTempC { get; set; }

    public string AlgorithmVersion { get; set; } = null!;

    public DateTime GeneratedAt { get; set; }

    public virtual StyleTheme? AppliedTheme { get; set; }

    public virtual WeatherForecast Forecast { get; set; } = null!;

    public virtual ICollection<OutfitRecommendationItem> OutfitRecommendationItems { get; set; } = new List<OutfitRecommendationItem>();

    public virtual StyleQuizResult? StyleQuizResult { get; set; }

    public virtual User User { get; set; } = null!;

    public virtual UserStyleProfile? UserStyleProfile { get; set; }
}
