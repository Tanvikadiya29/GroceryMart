using GroceryMart.Web.Services.Interfaces;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;

namespace GroceryMart.Web.Services.Implementations;

public class ImageService : IImageService
{
    private const long MaxBytes = 2 * 1024 * 1024;       // 2 MB, per the plan
    private const int MaxWidth = 800;                    // wider images are scaled down, never up
    private const long MaxPixels = 25_000_000;           // guards against "decompression bomb" images
    private const string WebFolder = "/images/products/";

    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly string[] AllowedContentTypes = { "image/jpeg", "image/png", "image/webp" };

    private readonly IWebHostEnvironment _env;

    public ImageService(IWebHostEnvironment env) => _env = env;

    public async Task<(string? Path, string? Error)> SaveProductImageAsync(IFormFile file)
    {
        if (file.Length == 0) return (null, "The image file is empty.");
        if (file.Length > MaxBytes) return (null, "Image must be 2 MB or smaller.");

        // Whitelist by extension AND declared type. Both can be faked, so the real check is the decode below.
        var extension = System.IO.Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension) || !AllowedContentTypes.Contains(file.ContentType.ToLowerInvariant()))
            return (null, "Only JPG, PNG or WEBP images are allowed.");

        try
        {
            await using var stream = file.OpenReadStream();

            var info = await Image.IdentifyAsync(stream);   // reads only the header: cheap
            if ((long)info.Width * info.Height > MaxPixels)
                return (null, "Image dimensions are too large.");
            stream.Position = 0;

            using var image = await Image.LoadAsync(stream); // throws if the bytes are not really an image
            if (image.Width > MaxWidth)
                image.Mutate(x => x.Resize(MaxWidth, 0));    // height 0 = keep the aspect ratio

            // The file name is a new GUID: the uploader's name is never used, so path tricks are impossible.
            var fileName = $"{Guid.NewGuid():N}.webp";
            var folder = System.IO.Path.Combine(_env.WebRootPath, "images", "products");
            Directory.CreateDirectory(folder);
            await image.SaveAsWebpAsync(System.IO.Path.Combine(folder, fileName));

            return (WebFolder + fileName, null);
        }
        catch (Exception ex) when (ex is ImageFormatException or NotSupportedException)
        {
            return (null, "That file is not a valid image.");
        }
    }

    public async Task<(string? FileName, string? Error)> SaveAvatarAsync(IFormFile file)
    {
        if (file.Length == 0) return (null, "The image file is empty.");
        if (file.Length > MaxBytes) return (null, "Photo must be 2 MB or smaller.");

        var extension = System.IO.Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension) || !AllowedContentTypes.Contains(file.ContentType.ToLowerInvariant()))
            return (null, "Only JPG, PNG or WEBP photos are allowed.");

        try
        {
            await using var stream = file.OpenReadStream();
            var info = await Image.IdentifyAsync(stream);
            if ((long)info.Width * info.Height > MaxPixels) return (null, "Image dimensions are too large.");
            stream.Position = 0;

            using var image = await Image.LoadAsync(stream);
            // Crop: scale so the short side is 256, then cut the middle square.
            image.Mutate(x => x.Resize(new ResizeOptions { Size = new Size(256, 256), Mode = ResizeMode.Crop }));

            var fileName = $"{Guid.NewGuid():N}.webp";
            var folder = System.IO.Path.Combine(_env.WebRootPath, "images", "avatars");
            Directory.CreateDirectory(folder);
            await image.SaveAsWebpAsync(System.IO.Path.Combine(folder, fileName));
            return (fileName, null);
        }
        catch (Exception ex) when (ex is ImageFormatException or NotSupportedException)
        {
            return (null, "That file is not a valid image.");
        }
    }

    public void DeleteAvatar(string? fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return;
        var safe = System.IO.Path.GetFileName(fileName);           // strips any folder parts
        if (safe != fileName) return;
        var fullPath = System.IO.Path.Combine(_env.WebRootPath, "images", "avatars", safe);
        if (File.Exists(fullPath)) File.Delete(fullPath);
    }

    public void Delete(string? webPath)
    {
        if (string.IsNullOrEmpty(webPath) || !webPath.StartsWith(WebFolder, StringComparison.Ordinal)) return;

        // GetFileName strips any folder parts, so "../" cannot escape the products folder.
        var fileName = System.IO.Path.GetFileName(webPath);
        var fullPath = System.IO.Path.Combine(_env.WebRootPath, "images", "products", fileName);
        if (File.Exists(fullPath)) File.Delete(fullPath);
    }
}
