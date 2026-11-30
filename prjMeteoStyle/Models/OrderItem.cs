using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class OrderItem
{
    public long OrderItemId { get; set; }

    public long OrderId { get; set; }

    public long UserId { get; set; }

    public long ProductId { get; set; }

    public long VariantId { get; set; }

    public string ItemName { get; set; } = null!;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public virtual ICollection<DigitalWardrobesItem> DigitalWardrobesItems { get; set; } = new List<DigitalWardrobesItem>();

    public virtual ICollection<InventoryMovement> InventoryMovements { get; set; } = new List<InventoryMovement>();

    public virtual Order Order { get; set; } = null!;

    public virtual ICollection<ProductReview> ProductReviews { get; set; } = new List<ProductReview>();

    public virtual ProductVariant ProductVariant { get; set; } = null!;
}
