using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;

namespace GroceryMart.Web.Services.Implementations;

public class AdminCategoryService : IAdminCategoryService
{
    private readonly ICategoryRepository _categories;

    public AdminCategoryService(ICategoryRepository categories) => _categories = categories;

    public async Task<List<CategoryAdminRowViewModel>> GetAllAsync() =>
        (await _categories.GetAllWithCountAsync())
            .Select(x => new CategoryAdminRowViewModel
            {
                Id = x.Category.Id,
                Name = x.Category.Name,
                Slug = x.Category.Slug,
                DisplayOrder = x.Category.DisplayOrder,
                IsActive = x.Category.IsActive,
                ProductCount = x.ProductCount
            })
            .ToList();

    public async Task<CategoryFormViewModel?> GetForEditAsync(int id)
    {
        var c = await _categories.GetByIdAsync(id);
        return c is null ? null : new CategoryFormViewModel
        {
            Id = c.Id,
            Name = c.Name,
            DisplayOrder = c.DisplayOrder,
            IsActive = c.IsActive
        };
    }

    public async Task CreateAsync(CategoryFormViewModel model)
    {
        var category = new Category
        {
            Name = model.Name.Trim(),
            Slug = await UniqueSlugAsync(model.Name),
            DisplayOrder = model.DisplayOrder,
            IsActive = model.IsActive
        };
        await _categories.AddAsync(category);
    }

    public async Task<ServiceResult> UpdateAsync(CategoryFormViewModel model)
    {
        var category = await _categories.GetByIdAsync(model.Id);
        if (category is null) return new ServiceResult(false, "Category not found.");

        // The slug is NOT regenerated on edit: it is part of public URLs and should stay stable.
        category.Name = model.Name.Trim();
        category.DisplayOrder = model.DisplayOrder;
        category.IsActive = model.IsActive;
        await _categories.SaveAsync();
        return new ServiceResult(true);
    }

    public async Task<bool?> ToggleActiveAsync(int id)
    {
        var category = await _categories.GetByIdAsync(id);
        if (category is null) return null;

        category.IsActive = !category.IsActive;
        await _categories.SaveAsync();
        return category.IsActive;
    }

    // "fruits" taken? try "fruits-2", "fruits-3" ...
    private async Task<string> UniqueSlugAsync(string name)
    {
        var baseSlug = SlugHelper.Generate(name);
        var slug = baseSlug;
        for (var i = 2; await _categories.SlugExistsAsync(slug); i++)
            slug = $"{baseSlug}-{i}";
        return slug;
    }
}
