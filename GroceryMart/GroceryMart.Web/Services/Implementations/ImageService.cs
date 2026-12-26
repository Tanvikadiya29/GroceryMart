using GroceryMart.Web.Services.Interfaces;
using SkiaSharp;

namespace GroceryMart.Web.Services.Implementations;

// Image work uses SkiaSharp (MIT licence, free for any use). Every upload is really decoded, so a renamed
// text file or a script can never end up in wwwroot: only a freshly re-encoded .webp with a new GUID name is saved.
public class ImageService : IImageService
{
    private const long MaxBytes = 2 * 1024 * 1024;       // 2 MB, per the plan
    private const int MaxWidth = 800;                    // wider images are scaled down, never up
    private const int AvatarSize = 256;
    private const long MaxPixels = 25_000_000;           // guards against "decompression bomb" images
    private const int WebpQuality = 80;
    private const string WebFolder = "/images/products/";

    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly string[] AllowedContentTypes = { "image/jpeg", "image/png", "image/webp" };


    private readonly IWebHostEnvironment _env;

    public ImageService(IWebHostEnvironment env) => _env = env;

    public async Task<(string? Path, string? Error)> SaveProductImageAsync(IFormFile file)
    {
        var check = Validate(file, "Image");
        if (check is not null) return (null, check);

        var (bitmap, error) = await DecodeAsync(file);
        if (bitmap is null) return (null, error);
        using (bitmap)
        {
            using var image = SKImage.FromBitmap(bitmap);
            byte[] bytes;
            if (bitmap.Width > MaxWidth)
            {
                var height = Math.Max(1, (int)Math.Round(bitmap.Height * (MaxWidth / (double)bitmap.Width)));   // keep the aspect ratio
                using var small = bitmap.Resize(new SKImageInfo(MaxWidth, height), SKFilterQuality.High);
                if (small is null) return (null, "That file is not a valid image.");
                bytes = EncodeWebp(SKImage.FromBitmap(small));
            }
            else bytes = EncodeWebp(image);

            // The file name is a new GUID: the uploader's name is never used, so path tricks are impossible.
            var fileName = $"{Guid.NewGuid():N}.webp";
            var folder = System.IO.Path.Combine(_env.WebRootPath, "images", "products");
            Directory.CreateDirectory(folder);
            await File.WriteAllBytesAsync(System.IO.Path.Combine(folder, fileName), bytes);
            return (WebFolder + fileName, null);
        }
    }

    public async Task<(string? FileName, string? Error)> SaveAvatarAsync(IFormFile file)
    {
        var check = Validate(file, "Photo");
        if (check is not null) return (null, check);

        var (bitmap, error) = await DecodeAsync(file);
        if (bitmap is null) return (null, error);
        using (bitmap)
        {
            // Crop: take the middle square of the picture and scale it to 256 x 256.
            var side = Math.Min(bitmap.Width, bitmap.Height);
            var source = new SKRect((bitmap.Width - side) / 2f, (bitmap.Height - side) / 2f, (bitmap.Width + side) / 2f, (bitmap.Height + side) / 2f);
            using var surface = SKSurface.Create(new SKImageInfo(AvatarSize, AvatarSize));
            using (var src = SKImage.FromBitmap(bitmap))
            using (var paint = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true })
                surface.Canvas.DrawImage(src, source, new SKRect(0, 0, AvatarSize, AvatarSize), paint);
            var bytes = EncodeWebp(surface.Snapshot());

            var fileName = $"{Guid.NewGuid():N}.webp";
            var folder = System.IO.Path.Combine(_env.WebRootPath, "images", "avatars");
            Directory.CreateDirectory(folder);
            await File.WriteAllBytesAsync(System.IO.Path.Combine(folder, fileName), bytes);
            return (fileName, null);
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

    // ----- helpers -----

    // Whitelist by extension AND declared type. Both can be faked, so the real check is the decode below.
    private static string? Validate(IFormFile file, string noun)
    {
        if (file.Length == 0) return "The image file is empty.";
        if (file.Length > MaxBytes) return $"{noun} must be 2 MB or smaller.";
        var extension = System.IO.Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension) || !AllowedContentTypes.Contains(file.ContentType.ToLowerInvariant()))
            return $"Only JPG, PNG or WEBP {(noun == "Photo" ? "photos" : "images")} are allowed.";
        return null;
    }

    // Reads the header first (cheap) to refuse huge pictures, then decodes. Null bitmap = not a real image.
    private static async Task<(SKBitmap? Bitmap, string? Error)> DecodeAsync(IFormFile file)
    {
        const string notImage = "That file is not a valid image.";
        await using var upload = file.OpenReadStream();
        using var buffer = new MemoryStream();                       // max 2 MB; Skia needs a seekable stream
        await upload.CopyToAsync(buffer);
        buffer.Position = 0;

        using var codec = SKCodec.Create(buffer);
        if (codec is null) return (null, notImage);
        if ((long)codec.Info.Width * codec.Info.Height > MaxPixels) return (null, "Image dimensions are too large.");

        var bitmap = SKBitmap.Decode(codec);
        return bitmap is null ? (null, notImage) : (bitmap, null);
    }

    private static byte[] EncodeWebp(SKImage image)
    {
        using (image)
        using (var data = image.Encode(SKEncodedImageFormat.Webp, WebpQuality))
            return data.ToArray();
    }
}
