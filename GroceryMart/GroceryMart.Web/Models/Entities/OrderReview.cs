using System;
using System.Collections.Generic;

namespace GroceryMart.Web.Models.Entities;

public partial class OrderReview
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public string UserId { get; set; } = null!;

    public short DeliveryRating { get; set; }

    public decimal OverallRating { get; set; }

    public string? Comment { get; set; }

    public bool IsHidden { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Order Order { get; set; } = null!;

    public virtual ICollection<OrderReviewItem> OrderReviewItems { get; set; } = new List<OrderReviewItem>();
}
