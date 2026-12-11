using GroceryMart.Web.Models;
using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Interfaces;

public interface IAdminProductService
{
    Task<PagedResult<ProductAdminRowViewModel>> GetPageAsync(int page, int pageSize);

    // A form ready for Create (id = null) or Edit (id = product id). Null if that product does not exist.
    Task<ProductFormViewModel?> GetFormAsync(int? id);

    // Re-fills the category dropdown (and the saved image path on edit) when a form is shown again after an error.
    Task PrepareFormAsync(ProductFormViewModel model);

    Task<ServiceResult> CreateAsync(ProductFormViewModel model);
    Task<ServiceResult> UpdateAsync(ProductFormViewModel model);

    // Soft delete / restore: flips is_active, the row stays so old orders keep their product.
    Task<bool?> ToggleActiveAsync(int id);
}
