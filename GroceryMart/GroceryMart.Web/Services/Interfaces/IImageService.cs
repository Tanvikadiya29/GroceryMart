namespace GroceryMart.Web.Services.Interfaces;

public interface IImageService
{
    // Validates, resizes and stores an uploaded product image.
    // Returns the web path (e.g. "/images/products/ab12.webp") or an error message to show the admin.
    Task<(string? Path, string? Error)> SaveProductImageAsync(IFormFile file);

    // Deletes a previously saved product image. Ignores null and any path outside the products folder.
    void Delete(string? webPath);
}
