using System.ComponentModel.DataAnnotations;
using GroceryMart.Web.Models.Enums;

namespace GroceryMart.Web.Models.ViewModels;

public class TaxAdminRowViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public TaxType Type { get; set; }
    public decimal Rate { get; set; }
    public string AppliesTo { get; set; } = string.Empty;   // "All orders" or "Category: Fruits"
    public bool IsActive { get; set; }

    // 2.5 -> "2.5%", 20 -> "₹20"
    public string RateLabel => Type == TaxType.Percentage ? $"{Rate:0.##}%" : $"₹{Rate:0.##}";
    public string TypeLabel => Type == TaxType.Percentage ? "Percentage" : "Fixed amount";
}

public class TaxFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Type")]
    public TaxType Type { get; set; }

    [Range(0, 999.99, ErrorMessage = "Rate must be between 0 and 999.99.")]
    [Display(Name = "Rate (% or ₹)")]
    public decimal Rate { get; set; }

    [Display(Name = "Applies to")]
    public TaxAppliesTo AppliesTo { get; set; }

    [Display(Name = "Category")]
    public int? CategoryId { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    // Filled by the controller for the dropdown; never posted back.
    public List<CategoryOption> Categories { get; set; } = new();

    // Cross-field rules that single-property attributes cannot express.
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (Type == TaxType.Percentage && Rate > 100)
            yield return new ValidationResult("A percentage tax cannot be more than 100.", new[] { nameof(Rate) });

        if (AppliesTo == TaxAppliesTo.ByCategory && CategoryId is null)
            yield return new ValidationResult("Choose a category for a category-wise tax.", new[] { nameof(CategoryId) });
    }
}
