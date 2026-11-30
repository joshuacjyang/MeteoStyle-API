using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class StyleQuizResultScore
{
    public long ResultId { get; set; }

    public long ThemeId { get; set; }

    public decimal ScorePct { get; set; }

    public virtual StyleQuizResult Result { get; set; } = null!;

    public virtual StyleTheme Theme { get; set; } = null!;
}
