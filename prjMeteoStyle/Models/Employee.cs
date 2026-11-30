using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class Employee
{
    public long EmployeeId { get; set; }

    public string EmployeeName { get; set; } = null!;

    public string Role { get; set; } = null!;

    public virtual ICollection<GoodsReceipt> GoodsReceipts { get; set; } = new List<GoodsReceipt>();

    public virtual ICollection<InventoryMovement> InventoryMovements { get; set; } = new List<InventoryMovement>();

    public virtual ICollection<PurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseOrder>();
}
