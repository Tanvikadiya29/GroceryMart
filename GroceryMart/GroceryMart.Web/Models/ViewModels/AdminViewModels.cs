using System.ComponentModel.DataAnnotations;

namespace GroceryMart.Web.Models.ViewModels;

public class CategoryAdminRowViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public int ProductCount { get; set; }
}

// One form for both Create and Edit. The slug is not here: it is generated from the name.
public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 1000, ErrorMessage = "Display order must be between 0 and 1000.")]
    [Display(Name = "Display order")]
    public int DisplayOrder { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

public class ProductAdminRowViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int StockQty { get; set; }
    public bool IsActive { get; set; }
    public string? ImagePath { get; set; }
}

public record CategoryOption(int Id, string Name);

public class ProductFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose a category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Required, StringLength(50)]
    [Display(Name = "Unit (e.g. 1 kg, 12 pcs)")]
    public string Unit { get; set; } = string.Empty;

    [Range(0.01, 99999.99, ErrorMessage = "Price must be between 0.01 and 99999.99.")]
    [Display(Name = "Price per unit (₹)")]
    public decimal PricePerUnit { get; set; }

    [Range(0, 1000000, ErrorMessage = "Stock must be 0 or more.")]
    [Display(Name = "Stock quantity")]
    public int StockQty { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public string? ExistingImagePath { get; set; }

    [Display(Name = "Remove current image")]
    public bool RemoveImage { get; set; }

    [Display(Name = "Image (JPG, PNG or WEBP, max 2 MB)")]
    public IFormFile? Image { get; set; }

    // Filled by the controller for the dropdown; never posted back.
    public List<CategoryOption> Categories { get; set; } = new();
}
