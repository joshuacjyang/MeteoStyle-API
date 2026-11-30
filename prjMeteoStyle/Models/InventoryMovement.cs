using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class InventoryMovement
{
    public long MovementId { get; set; }

    public long InventoryId { get; set; }

    public long? ReceiptItemId { get; set; }

    public long? OrderItemId { get; set; }

    public long? EmployeeId { get; set; }

    public string EventKey { get; set; } = null!;

    public string MovementType { get; set; } = null!;

    public int QuantityDelta { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Employee? Employee { get; set; }

    public virtual Inventory Inventory { get; set; } = null!;

    public virtual OrderItem? OrderItem { get; set; }

    public virtual GoodsReceiptItem? ReceiptItem { get; set; }
}
