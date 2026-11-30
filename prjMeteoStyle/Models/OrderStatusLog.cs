using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class OrderStatusLog
{
    public long LogId { get; set; }

    public long OrderId { get; set; }

    public string? FromStatus { get; set; }

    public string ToStatus { get; set; } = null!;

    public string ChangedByType { get; set; } = null!;

    public long? ChangedById { get; set; }

    public DateTime ChangedAt { get; set; }

    public virtual Order Order { get; set; } = null!;
}
