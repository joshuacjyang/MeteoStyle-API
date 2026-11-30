using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class OutfitItem
{
    public long OutfitItemId { get; set; }

    public long OutfitId { get; set; }

    public long? ImageId { get; set; }

    public long? ProductId { get; set; }

    public long? VariantId { get; set; }

    public string? CustomBrand { get; set; }

    public string? CustomName { get; set; }

    public string? SizeWorn { get; set; }

    public string? FitNote { get; set; }

    public decimal? PosX { get; set; }

    public decimal? PosY { get; set; }

    public int SortOrder { get; set; }

    public virtual OutfitPost Outfit { get; set; } = null!;

    public virtual OutfitImage? OutfitImage { get; set; }

    public virtual Product? Product { get; set; }

    public virtual ProductVariant? ProductVariant { get; set; }
}
