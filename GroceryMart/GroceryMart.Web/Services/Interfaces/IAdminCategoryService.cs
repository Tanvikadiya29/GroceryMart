using GroceryMart.Web.Models;
using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Interfaces;

public interface IAdminCategoryService
{
    Task<List<CategoryAdminRowViewModel>> GetAllAsync();
    Task<CategoryFormViewModel?> GetForEditAsync(int id);
    Task CreateAsync(CategoryFormViewModel model);
    Task<ServiceResult> UpdateAsync(CategoryFormViewModel model);

    // Flips is_active. Returns the new state, or null if the category does not exist.
    Task<bool?> ToggleActiveAsync(int id);
}
