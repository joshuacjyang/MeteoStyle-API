using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class StyleQuizQuestion
{
    public long QuestionId { get; set; }

    public long QuizId { get; set; }

    public string QuestionText { get; set; } = null!;

    public int SortOrder { get; set; }

    public virtual StyleQuiz Quiz { get; set; } = null!;

    public virtual ICollection<StyleQuizOption> StyleQuizOptions { get; set; } = new List<StyleQuizOption>();
}
