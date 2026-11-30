using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class StyleQuizOption
{
    public long OptionId { get; set; }

    public long QuestionId { get; set; }

    public long ThemeId { get; set; }

    public string? OptionText { get; set; }

    public string? ImageUrl { get; set; }

    public int SortOrder { get; set; }

    public virtual StyleQuizQuestion Question { get; set; } = null!;

    public virtual StyleTheme Theme { get; set; } = null!;
}
