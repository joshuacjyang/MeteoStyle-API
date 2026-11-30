using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class GoodsReceipt
{
    public long ReceiptId { get; set; }

    public long PoId { get; set; }

    public long EmployeeId { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime? PostedAt { get; set; }

    public virtual Employee Employee { get; set; } = null!;

    public virtual ICollection<GoodsReceiptItem> GoodsReceiptItems { get; set; } = new List<GoodsReceiptItem>();

    public virtual PurchaseOrder Po { get; set; } = null!;
}
