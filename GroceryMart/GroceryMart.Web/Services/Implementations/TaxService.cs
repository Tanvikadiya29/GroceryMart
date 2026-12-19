using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;

namespace GroceryMart.Web.Services.Implementations;

public class TaxService : ITaxService
{
    // Business rule from the plan: the delivery charge is waived when the subtotal (before tax) is above this.
    public const decimal FreeDeliveryAbove = 500m;

    private readonly ITaxRepository _taxes;

    public TaxService(ITaxRepository taxes) => _taxes = taxes;

    public async Task<TaxBreakdown> CalculateAsync(IReadOnlyCollection<TaxableLine> lines)
    {
        var result = new TaxBreakdown { SubTotal = lines.Sum(l => l.LineTotal) };
        if (result.SubTotal <= 0) return result;

        foreach (var tax in (await _taxes.GetAllAsync()).Where(t => t.IsActive))
        {
            // Which part of the basket does this tax apply to?
            var baseAmount = (TaxAppliesTo)tax.AppliesTo == TaxAppliesTo.ByCategory
                ? lines.Where(l => l.CategoryId == tax.CategoryId).Sum(l => l.LineTotal)
                : result.SubTotal;
            if (baseAmount <= 0) continue;                     // category tax, but nothing from that category

            var isPercent = (TaxType)tax.Type == TaxType.Percentage;
            var amount = isPercent ? Math.Round(baseAmount * tax.Rate / 100m, 2, MidpointRounding.AwayFromZero) : tax.Rate;

            var isDelivery = !isPercent && tax.Name.Contains("delivery", StringComparison.OrdinalIgnoreCase);
            var waived = isDelivery && result.SubTotal > FreeDeliveryAbove;

            result.Lines.Add(new TaxLineViewModel { Name = tax.Name, Rate = tax.Rate, Amount = waived ? 0 : amount, Waived = waived });
        }
        return result;
    }
}
