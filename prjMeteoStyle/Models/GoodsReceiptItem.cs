using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class GoodsReceiptItem
{
    public long ReceiptItemId { get; set; }

    public long ReceiptId { get; set; }

    public long PoId { get; set; }

    public long PoDetailId { get; set; }

    public int ReceivedQuantity { get; set; }

    public virtual GoodsReceipt GoodsReceipt { get; set; } = null!;

    public virtual InventoryMovement? InventoryMovement { get; set; }

    public virtual PurchaseOrderDetail PurchaseOrderDetail { get; set; } = null!;
}
