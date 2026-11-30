using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class WeatherForecast
{
    public long ForecastId { get; set; }

    public string Source { get; set; } = null!;

    public string AreaCode { get; set; } = null!;

    public string AreaName { get; set; } = null!;

    public DateOnly LocalDate { get; set; }

    public DateTime ValidFrom { get; set; }

    public DateTime ValidTo { get; set; }

    public DateTime FetchedAt { get; set; }

    public decimal AirTempC { get; set; }

    public decimal? ApparentTempC { get; set; }

    public byte? RainProbability { get; set; }

    public virtual ICollection<OutfitRecommendation> OutfitRecommendations { get; set; } = new List<OutfitRecommendation>();
}
