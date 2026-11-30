using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class OutfitLike
{
    public long LikeId { get; set; }

    public long OutfitId { get; set; }

    public long UserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual OutfitPost Outfit { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
