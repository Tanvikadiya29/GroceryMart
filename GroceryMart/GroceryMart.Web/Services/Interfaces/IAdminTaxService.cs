using GroceryMart.Web.Models;
using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Interfaces;

public interface IAdminTaxService
{
    Task<List<TaxAdminRowViewModel>> GetAllAsync();
    Task<TaxFormViewModel?> GetFormAsync(int? id);          // null id = blank Create form
    Task PrepareFormAsync(TaxFormViewModel model);          // reloads the category dropdown
    Task<ServiceResult> CreateAsync(TaxFormViewModel model);
    Task<ServiceResult> UpdateAsync(TaxFormViewModel model);
    Task<bool?> ToggleActiveAsync(int id);
    Task<bool> DeleteAsync(int id);
}
