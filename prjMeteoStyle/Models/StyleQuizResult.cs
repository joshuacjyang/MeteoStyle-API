using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class StyleQuizResult
{
    public long ResultId { get; set; }

    public long ProfileId { get; set; }

    public long QuizId { get; set; }

    public string ResultCode { get; set; } = null!;

    public DateTime CompletedAt { get; set; }

    public long? ThemeId { get; set; }

    public virtual ICollection<OutfitRecommendation> OutfitRecommendations { get; set; } = new List<OutfitRecommendation>();

    public virtual UserStyleProfile Profile { get; set; } = null!;

    public virtual StyleQuiz Quiz { get; set; } = null!;

    public virtual ICollection<StyleQuizResultScore> StyleQuizResultScores { get; set; } = new List<StyleQuizResultScore>();

    public virtual StyleTheme? Theme { get; set; }
}
