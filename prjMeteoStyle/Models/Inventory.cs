using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class Inventory
{
    public long InventoryId { get; set; }

    public long WarehouseId { get; set; }

    public long VariantId { get; set; }

    public int StockQuantity { get; set; }

    public int SafetyStock { get; set; }

    public DateTime LastUpdated { get; set; }

    public virtual ICollection<InventoryMovement> InventoryMovements { get; set; } = new List<InventoryMovement>();

    public virtual ProductVariant Variant { get; set; } = null!;

    public virtual Warehouse Warehouse { get; set; } = null!;
}
