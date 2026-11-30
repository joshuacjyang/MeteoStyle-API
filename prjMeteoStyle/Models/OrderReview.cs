using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class OrderReview
{
    public long OrderreviewId { get; set; }

    public long UserId { get; set; }

    public long OrderId { get; set; }

    public byte Rating { get; set; }

    public string? Content { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Order Order { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
