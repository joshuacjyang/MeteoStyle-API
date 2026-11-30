using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class OutfitRecommendationItem
{
    public long RecommendationId { get; set; }

    public long ProductId { get; set; }

    public short RankNo { get; set; }

    public decimal Score { get; set; }

    public string Reason { get; set; } = null!;

    public virtual Product Product { get; set; } = null!;

    public virtual OutfitRecommendation Recommendation { get; set; } = null!;
}
