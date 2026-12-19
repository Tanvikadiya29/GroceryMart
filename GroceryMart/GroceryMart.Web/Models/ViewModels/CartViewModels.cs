namespace GroceryMart.Web.Models.ViewModels;

public class CartItemViewModel
{
    public int ProductId { get; set; }
    public int CategoryId { get; set; }             // needed for category-wise taxes
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public string? ImagePath { get; set; }
    public decimal UnitPrice { get; set; }          // the CURRENT product price
    public int Quantity { get; set; }
    public int MaxQuantity { get; set; }            // min(per-item limit, stock)
    public bool Available { get; set; }             // active and in stock
    public bool PriceChanged { get; set; }          // price differs from when it was added
    public string? Note { get; set; }               // why it cannot be bought, e.g. "Only 2 left"
    public decimal LineTotal => UnitPrice * Quantity;
}

public class CartViewModel
{
    public List<CartItemViewModel> Items { get; set; } = new();
    public int ItemCount => Items.Sum(i => i.Quantity);
    public bool HasUnavailable => Items.Any(i => !i.Available);
    public bool IsEmpty => Items.Count == 0;

    // Unavailable items are not charged, so they are left out of the subtotal.
    public decimal Subtotal => Items.Where(i => i.Available).Sum(i => i.LineTotal);

    // Taxes and charges for the available items (filled in by CartService from TaxService).
    public TaxBreakdown Breakdown { get; set; } = new();
}

// What the AJAX endpoints send back. Money is pre-formatted so JavaScript only has to display it.
public class CartActionResult
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public int Count { get; set; }                   // total quantity for the header badge
    public string Subtotal { get; set; } = "0.00";
    public List<SummaryLine> TaxLines { get; set; } = new();   // CGST, SGST, delivery... for the live summary
    public string GrandTotal { get; set; } = "0.00";
    public int? ProductId { get; set; }
    public int Quantity { get; set; }                // 0 when the item was removed
    public string LineTotal { get; set; } = "0.00";
    public int MaxQuantity { get; set; }
}

// One row of the cart/checkout summary, already formatted for display ("₹40.00" or "Free").
public class SummaryLine
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
