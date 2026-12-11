using GroceryMart.Web.Infrastructure;
using GroceryMart.Web.Models;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;

namespace GroceryMart.Web.Services.Implementations;

public class AdminProductService : IAdminProductService
{
    private readonly IProductRepository _products;
    private readonly ICategoryRepository _categories;
    private readonly IImageService _images;

    public AdminProductService(IProductRepository products, ICategoryRepository categories, IImageService images)
    {
        _products = products;
        _categories = categories;
        _images = images;
    }

    public async Task<PagedResult<ProductAdminRowViewModel>> GetPageAsync(int page, int pageSize)
    {
        var result = await _products.GetAdminPageAsync(page, pageSize);
        var rows = result.Items.Select(p => new ProductAdminRowViewModel
        {
            Id = p.Id,
            Name = p.Name,
            Slug = p.Slug,
            CategoryName = p.Category.Name,
            Unit = p.Unit,
            Price = p.PricePerUnit,
            StockQty = p.StockQty,
            IsActive = p.IsActive,
            ImagePath = p.ImagePath
        }).ToList();
        return new PagedResult<ProductAdminRowViewModel>(rows, result.Page, result.PageSize, result.TotalCount);
    }

    public async Task<ProductFormViewModel?> GetFormAsync(int? id)
    {
        var model = new ProductFormViewModel();
        if (id is not null)
        {
            var p = await _products.GetByIdAsync(id.Value);
            if (p is null) return null;
            model.Id = p.Id;
            model.Name = p.Name;
            model.Description = p.Description;
            model.CategoryId = p.CategoryId;
            model.Unit = p.Unit;
            model.PricePerUnit = p.PricePerUnit;
            model.StockQty = p.StockQty;
            model.IsActive = p.IsActive;
            model.ExistingImagePath = p.ImagePath;
        }
        await PrepareFormAsync(model);
        return model;
    }

    public async Task PrepareFormAsync(ProductFormViewModel model)
    {
        model.Categories = (await _categories.GetAllWithCountAsync())
            .Select(x => new CategoryOption(x.Category.Id, x.Category.Name))
            .ToList();
    }

    public async Task<ServiceResult> CreateAsync(ProductFormViewModel model)
    {
        if (await _categories.GetByIdAsync(model.CategoryId) is null)
            return new ServiceResult(false, "Choose a valid category.");

        string? imagePath = null;
        if (model.Image is { Length: > 0 })
        {
            var (path, error) = await _images.SaveProductImageAsync(model.Image);
            if (error is not null) return new ServiceResult(false, error);
            imagePath = path;
        }

        var product = new Product
        {
            Name = model.Name.Trim(),
            Slug = await UniqueSlugAsync(model.Name, null),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            ImagePath = imagePath,
            CategoryId = model.CategoryId,
            Unit = model.Unit.Trim(),
            PricePerUnit = model.PricePerUnit,
            StockQty = model.StockQty,
            IsActive = model.IsActive
        };

        try
        {
            await _products.AddAsync(product);
        }
        catch
        {
            _images.Delete(imagePath);   // do not leave an orphan file if the database save failed
            throw;
        }
        return new ServiceResult(true);
    }

    public async Task<ServiceResult> UpdateAsync(ProductFormViewModel model)
    {
        var product = await _products.GetByIdAsync(model.Id);
        if (product is null) return new ServiceResult(false, "Product not found.");
        if (await _categories.GetByIdAsync(model.CategoryId) is null)
            return new ServiceResult(false, "Choose a valid category.");

        string? newImage = null;
        if (model.Image is { Length: > 0 })
        {
            var (path, error) = await _images.SaveProductImageAsync(model.Image);
            if (error is not null) return new ServiceResult(false, error);
            newImage = path;
        }

        var oldImage = product.ImagePath;

        // The slug is not regenerated: public product URLs should stay stable.
        product.Name = model.Name.Trim();
        product.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        product.CategoryId = model.CategoryId;
        product.Unit = model.Unit.Trim();
        product.PricePerUnit = model.PricePerUnit;
        product.StockQty = model.StockQty;
        product.IsActive = model.IsActive;
        // A new upload replaces the image; otherwise "Remove current image" clears it.
        var removeOld = newImage is not null || model.RemoveImage;
        if (newImage is not null) product.ImagePath = newImage;
        else if (model.RemoveImage) product.ImagePath = null;
        // updated_at is "timestamp without time zone": Npgsql only accepts Kind=Unspecified there.
        product.UpdatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);

        try
        {
            await _products.SaveAsync();
        }
        catch
        {
            _images.Delete(newImage);
            throw;
        }

        if (removeOld) _images.Delete(oldImage);   // replaced or removed image is no longer needed
        return new ServiceResult(true);
    }

    public async Task<bool?> ToggleActiveAsync(int id)
    {
        var product = await _products.GetByIdAsync(id);
        if (product is null) return null;

        product.IsActive = !product.IsActive;
        product.UpdatedAt = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
        await _products.SaveAsync();
        return product.IsActive;
    }

    private async Task<string> UniqueSlugAsync(string name, int? excludeId)
    {
        var baseSlug = SlugHelper.Generate(name);
        var slug = baseSlug;
        for (var i = 2; await _products.SlugExistsAsync(slug, excludeId); i++)
            slug = $"{baseSlug}-{i}";
        return slug;
    }
}
