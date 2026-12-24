using System;
using System.Collections.Generic;

namespace GroceryMart.Web.Models.Entities;

public partial class WalletTransaction
{
    public int Id { get; set; }

    public string UserId { get; set; } = null!;

    public decimal Amount { get; set; }

    public int Type { get; set; }

    public int? OrderId { get; set; }

    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Order? Order { get; set; }
}
