using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Interfaces;

// The ONE place that works out taxes and charges. The cart page, the checkout page and the order that is saved
// all call this, so the three can never show different numbers.
public interface ITaxService
{
    Task<TaxBreakdown> CalculateAsync(IReadOnlyCollection<TaxableLine> lines);
}
