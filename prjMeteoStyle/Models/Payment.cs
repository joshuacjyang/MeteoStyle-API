using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class Payment
{
    public long PaymentId { get; set; }

    public long OrderId { get; set; }

    public string Provider { get; set; } = null!;

    public string? ProviderTradeNo { get; set; }

    public string Status { get; set; } = null!;

    public decimal Amount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? PaidAt { get; set; }

    public virtual Order Order { get; set; } = null!;
}
