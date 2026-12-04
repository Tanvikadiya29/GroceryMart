using System;
using System.Collections.Generic;

namespace GroceryMart.Web.Models.Entities;

public partial class TaxConfig
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public int Type { get; set; }

    public decimal Rate { get; set; }

    public int AppliesTo { get; set; }

    public int? CategoryId { get; set; }

    public bool IsActive { get; set; }

    public virtual Category? Category { get; set; }
}
