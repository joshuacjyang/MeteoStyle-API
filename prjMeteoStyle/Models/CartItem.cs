using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class CartItem
{
    public long CartId { get; set; }

    public long VariantId { get; set; }

    public int Quantity { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual Cart Cart { get; set; } = null!;

    public virtual ProductVariant Variant { get; set; } = null!;
}
