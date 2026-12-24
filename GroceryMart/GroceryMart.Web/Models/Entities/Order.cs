using System;
using System.Collections.Generic;

namespace GroceryMart.Web.Models.Entities;

public partial class Order
{
    public int Id { get; set; }

    public string OrderNumber { get; set; } = null!;

    public string UserId { get; set; } = null!;

    public int Status { get; set; }

    public string ShippingAddress { get; set; } = null!;

    public string ShippingCity { get; set; } = null!;

    public string ShippingPincode { get; set; } = null!;

    public decimal SubTotal { get; set; }

    public decimal TaxTotal { get; set; }

    public decimal GrandTotal { get; set; }

    public string? RazorpayOrderId { get; set; }

    public string? RazorpayPaymentId { get; set; }

    public string? RazorpaySignature { get; set; }

    public string? ReceiptPath { get; set; }

    public DateTime PlacedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? CancelReason { get; set; }

    public DateTime? CancelledAt { get; set; }

    public decimal WalletUsed { get; set; }

    public string? DeliveryAgentId { get; set; }

    public DateTime? DeliveredAt { get; set; }

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual OrderReview? OrderReview { get; set; }

    public virtual ICollection<OrderTaxDetail> OrderTaxDetails { get; set; } = new List<OrderTaxDetail>();

    public virtual WalletTransaction? WalletTransaction { get; set; }
}
