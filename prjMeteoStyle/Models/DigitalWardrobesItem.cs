using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class DigitalWardrobesItem
{
    public long WardrobeId { get; set; }

    public long? VariantId { get; set; }

    public string? CustomName { get; set; }

    public string? CustomImageUrl { get; set; }

    public DateTime AddedAt { get; set; }

    public long ClosetId { get; set; }

    public long? OrderItemId { get; set; }

    public long UserId { get; set; }

    public string SourceType { get; set; } = null!;

    public virtual DigitalWardrobe DigitalWardrobe { get; set; } = null!;

    public virtual OrderItem? OrderItem { get; set; }

    public virtual User User { get; set; } = null!;

    public virtual ProductVariant? Variant { get; set; }
}
