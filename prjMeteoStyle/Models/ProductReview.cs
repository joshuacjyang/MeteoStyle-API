using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class ProductReview
{
    public long ReviewId { get; set; }

    public long UserId { get; set; }

    public long OrderItemId { get; set; }

    public byte Rating { get; set; }

    public string? Content { get; set; }

    public DateTime CreatedAt { get; set; }

    public long ProductId { get; set; }

    public virtual OrderItem OrderItem { get; set; } = null!;

    public virtual Product Product { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
