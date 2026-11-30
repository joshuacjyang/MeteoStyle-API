using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class DigitalWardrobe
{
    public long ClosetId { get; set; }

    public long UserId { get; set; }

    public string Name { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<DigitalWardrobesItem> DigitalWardrobesItems { get; set; } = new List<DigitalWardrobesItem>();

    public virtual User User { get; set; } = null!;
}
