using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class OutfitImage
{
    public long ImageId { get; set; }

    public long OutfitId { get; set; }

    public string ImageUrl { get; set; } = null!;

    public int SortOrder { get; set; }

    public virtual OutfitPost Outfit { get; set; } = null!;

    public virtual ICollection<OutfitItem> OutfitItems { get; set; } = new List<OutfitItem>();
}
