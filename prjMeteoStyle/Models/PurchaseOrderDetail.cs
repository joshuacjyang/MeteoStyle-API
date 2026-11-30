using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class PurchaseOrderDetail
{
    public long PoDetailId { get; set; }

    public long PoId { get; set; }

    public long VariantId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitCost { get; set; }

    public virtual ICollection<GoodsReceiptItem> GoodsReceiptItems { get; set; } = new List<GoodsReceiptItem>();

    public virtual PurchaseOrder Po { get; set; } = null!;

    public virtual ProductVariant Variant { get; set; } = null!;
}
