namespace GroceryMart.Web.Services.Interfaces;

public interface IImageService
{
    // Validates, resizes and stores an uploaded product image.
    // Returns the web path (e.g. "/images/products/ab12.webp") or an error message to show the admin.
    Task<(string? Path, string? Error)> SaveProductImageAsync(IFormFile file);

    // Deletes a previously saved product image. Ignores null and any path outside the products folder.
    void Delete(string? webPath);

    // Profile photo: validated, cropped to a 256x256 square and stored as WebP in wwwroot/images/avatars.
    // Returns only the stored FILE NAME (e.g. "ab12.webp") or an error message.
    Task<(string? FileName, string? Error)> SaveAvatarAsync(IFormFile file);

    // Deletes an avatar by file name. Ignores null and anything that is not a plain file name.
    void DeleteAvatar(string? fileName);
}
