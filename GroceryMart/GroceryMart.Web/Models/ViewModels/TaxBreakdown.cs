namespace GroceryMart.Web.Models.ViewModels;

// One cart/order line as the tax calculator sees it: which category, how much money.
public record TaxableLine(int CategoryId, decimal LineTotal);

public class TaxLineViewModel
{
    public string Name { get; set; } = string.Empty;
    public decimal Rate { get; set; }       // 2.5 for 2.5%, or the fixed rupee amount
    public decimal Amount { get; set; }     // what is actually charged (0 when waived)
    public bool Waived { get; set; }        // shown as "Free", never saved on an order
}

// The result of working out taxes and charges for a basket.
public class TaxBreakdown
{
    public decimal SubTotal { get; set; }
    public List<TaxLineViewModel> Lines { get; set; } = new();
    public decimal TaxTotal => Lines.Sum(l => l.Amount);
    public decimal GrandTotal => SubTotal + TaxTotal;
}
