using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class ProductVariant
{
    public long VariantId { get; set; }

    public long ProductId { get; set; }

    public string Sku { get; set; } = null!;

    public string Color { get; set; } = null!;

    public string Size { get; set; } = null!;

    public bool IsActive { get; set; }

    public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

    public virtual ICollection<DigitalWardrobesItem> DigitalWardrobesItems { get; set; } = new List<DigitalWardrobesItem>();

    public virtual ICollection<Inventory> Inventories { get; set; } = new List<Inventory>();

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual ICollection<OutfitItem> OutfitItems { get; set; } = new List<OutfitItem>();

    public virtual Product Product { get; set; } = null!;

    public virtual ICollection<ProductImage> ProductImages { get; set; } = new List<ProductImage>();

    public virtual ICollection<PurchaseOrderDetail> PurchaseOrderDetails { get; set; } = new List<PurchaseOrderDetail>();
}
