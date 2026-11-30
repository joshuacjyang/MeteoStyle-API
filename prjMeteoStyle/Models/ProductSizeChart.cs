using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class ProductSizeChart
{
    public long ChartId { get; set; }

    public long ProductId { get; set; }

    public string SizeLabel { get; set; } = null!;

    public decimal LengthCm { get; set; }

    public decimal? ChestCm { get; set; }

    public decimal? ShoulderCm { get; set; }

    public decimal? WaistCm { get; set; }

    public virtual Product Product { get; set; } = null!;
}
