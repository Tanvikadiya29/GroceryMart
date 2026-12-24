using System;
using System.Collections.Generic;

namespace GroceryMart.Web.Models.Entities;

public partial class OrderReviewItem
{
    public int Id { get; set; }

    public int ReviewId { get; set; }

    public int ProductId { get; set; }

    public short Rating { get; set; }

    public virtual Product Product { get; set; } = null!;

    public virtual OrderReview Review { get; set; } = null!;
}
