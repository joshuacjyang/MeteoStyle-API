using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class StyleQuiz
{
    public long QuizId { get; set; }

    public string Title { get; set; } = null!;

    public string Version { get; set; } = null!;

    public virtual ICollection<StyleQuizQuestion> StyleQuizQuestions { get; set; } = new List<StyleQuizQuestion>();

    public virtual ICollection<StyleQuizResult> StyleQuizResults { get; set; } = new List<StyleQuizResult>();
}
