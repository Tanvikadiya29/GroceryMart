using System;
using System.Collections.Generic;

namespace GroceryMart.Web.Models.Entities;

public partial class OrderTaxDetail
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public string TaxName { get; set; } = null!;

    public decimal TaxRate { get; set; }

    public decimal TaxAmount { get; set; }

    public virtual Order Order { get; set; } = null!;
}
