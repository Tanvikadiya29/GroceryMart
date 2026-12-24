using System;
using System.Collections.Generic;

namespace GroceryMart.Web.Models.Entities;

public partial class Product
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string Slug { get; set; } = null!;

    public string? Description { get; set; }

    public string? ImagePath { get; set; }

    public int CategoryId { get; set; }

    public string Unit { get; set; } = null!;

    public decimal PricePerUnit { get; set; }

    public int StockQty { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

    public virtual Category Category { get; set; } = null!;

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual ICollection<OrderReviewItem> OrderReviewItems { get; set; } = new List<OrderReviewItem>();
}
