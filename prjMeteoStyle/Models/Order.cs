using System;
using System.Collections.Generic;

namespace prjMeteoStyle.Models;

public partial class Order
{
    public long OrderId { get; set; }

    public long UserId { get; set; }

    public string Status { get; set; } = null!;

    public string Currency { get; set; } = null!;

    public decimal TotalAmount { get; set; }

    public string RecipientName { get; set; } = null!;

    public string RecipientPhone { get; set; } = null!;

    public string ShippingAddress { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime PaymentDeadline { get; set; }

    public DateTime? CompletedAt { get; set; }

    public string? ShippingMethod { get; set; }

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual ICollection<OrderReview> OrderReviews { get; set; } = new List<OrderReview>();

    public virtual ICollection<OrderStatusLog> OrderStatusLogs { get; set; } = new List<OrderStatusLog>();

    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public virtual Shipment? Shipment { get; set; }

    public virtual User User { get; set; } = null!;
}
