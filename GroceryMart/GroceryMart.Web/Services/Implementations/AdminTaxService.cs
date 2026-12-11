using GroceryMart.Web.Models;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;

namespace GroceryMart.Web.Services.Implementations;

public class AdminTaxService : IAdminTaxService
{
    private readonly ITaxRepository _taxes;
    private readonly ICategoryRepository _categories;

    public AdminTaxService(ITaxRepository taxes, ICategoryRepository categories)
    {
        _taxes = taxes;
        _categories = categories;
    }

    public async Task<List<TaxAdminRowViewModel>> GetAllAsync() =>
        (await _taxes.GetAllAsync()).Select(t => new TaxAdminRowViewModel
        {
            Id = t.Id,
            Name = t.Name,
            Type = (TaxType)t.Type,
            Rate = t.Rate,
            AppliesTo = (TaxAppliesTo)t.AppliesTo == TaxAppliesTo.ByCategory
                ? $"Category: {t.Category?.Name ?? "(deleted)"}"
                : "All orders",
            IsActive = t.IsActive
        }).ToList();

    public async Task<TaxFormViewModel?> GetFormAsync(int? id)
    {
        var model = new TaxFormViewModel();
        if (id is not null)
        {
            var t = await _taxes.GetByIdAsync(id.Value);
            if (t is null) return null;
            model.Id = t.Id;
            model.Name = t.Name;
            model.Type = (TaxType)t.Type;
            model.Rate = t.Rate;
            model.AppliesTo = (TaxAppliesTo)t.AppliesTo;
            model.CategoryId = t.CategoryId;
            model.IsActive = t.IsActive;
        }
        await PrepareFormAsync(model);
        return model;
    }

    public async Task PrepareFormAsync(TaxFormViewModel model)
    {
        model.Categories = (await _categories.GetAllWithCountAsync())
            .Select(x => new CategoryOption(x.Category.Id, x.Category.Name))
            .ToList();
    }

    public async Task<ServiceResult> CreateAsync(TaxFormViewModel model)
    {
        var tax = new TaxConfig();
        Apply(tax, model);
        await _taxes.AddAsync(tax);
        return new ServiceResult(true);
    }

    public async Task<ServiceResult> UpdateAsync(TaxFormViewModel model)
    {
        var tax = await _taxes.GetByIdAsync(model.Id);
        if (tax is null) return new ServiceResult(false, "Tax not found.");

        Apply(tax, model);
        await _taxes.SaveAsync();
        return new ServiceResult(true);
    }

    public async Task<bool?> ToggleActiveAsync(int id)
    {
        var tax = await _taxes.GetByIdAsync(id);
        if (tax is null) return null;

        tax.IsActive = !tax.IsActive;
        await _taxes.SaveAsync();
        return tax.IsActive;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var tax = await _taxes.GetByIdAsync(id);
        if (tax is null) return false;

        await _taxes.RemoveAsync(tax);
        return true;
    }

    private static void Apply(TaxConfig tax, TaxFormViewModel model)
    {
        tax.Name = model.Name.Trim();
        tax.Type = (int)model.Type;
        tax.Rate = model.Rate;
        tax.AppliesTo = (int)model.AppliesTo;
        // A tax for all orders must not keep a stale category from an earlier edit.
        tax.CategoryId = model.AppliesTo == TaxAppliesTo.ByCategory ? model.CategoryId : null;
        tax.IsActive = model.IsActive;
    }
}
