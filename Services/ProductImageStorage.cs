using System.Text.RegularExpressions;

namespace snap_sack_ecommerce_.Services;

public sealed class ImageUploadException(string message) : Exception(message);

public sealed class ProductImageStorage(IWebHostEnvironment environment, ILogger<ProductImageStorage> logger)
{
    public const long MaxUploadBytes = 5 * 1024 * 1024;
    private const string RelativeDirectory = "/uploads/products/";
    private static readonly Regex StoredImagePath = new(
        "^/uploads/products/[a-f0-9]{32}\\.(jpg|png|webp)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    public async Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length <= 0 || file.Length > MaxUploadBytes)
        {
            throw new ImageUploadException("Choose an image smaller than 5 MB.");
        }

        await using var source = file.OpenReadStream();
        var header = new byte[12];
        var read = 0;
        while (read < header.Length)
        {
            var count = await source.ReadAsync(header.AsMemory(read, header.Length - read), cancellationToken);
            if (count == 0) break;
            read += count;
        }
        var extension = DetectExtension(header, read);
        if (extension is null)
        {
            throw new ImageUploadException("Upload a valid JPEG, PNG, or WebP image.");
        }

        var fileName = $"{Guid.NewGuid():N}.{extension}";
        var directory = Path.Combine(environment.WebRootPath, "uploads", "products");
        Directory.CreateDirectory(directory);
        var physicalPath = Path.Combine(directory, fileName);
        source.Position = 0;
        try
        {
            await using var destination = new FileStream(physicalPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
            await source.CopyToAsync(destination, cancellationToken);
        }
        catch
        {
            try { File.Delete(physicalPath); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            throw;
        }
        return RelativeDirectory + fileName;
    }

    public Task DeleteIfManagedAsync(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl) || !StoredImagePath.IsMatch(imageUrl))
        {
            return Task.CompletedTask;
        }

        var fileName = Path.GetFileName(imageUrl);
        var directory = Path.GetFullPath(Path.Combine(environment.WebRootPath, "uploads", "products"));
        var path = Path.GetFullPath(Path.Combine(directory, fileName));
        if (!path.StartsWith(directory + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            return Task.CompletedTask;
        }

        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (IOException exception)
        {
            logger.LogWarning(exception, "Could not remove an unused managed product image.");
        }
        catch (UnauthorizedAccessException exception)
        {
            logger.LogWarning(exception, "Could not remove an unused managed product image.");
        }

        return Task.CompletedTask;
    }

    private static string? DetectExtension(byte[] header, int length)
    {
        if (length >= 3 && header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff) return "jpg";
        if (length >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return "png";
        if (length >= 12 && header.AsSpan(0, 4).SequenceEqual("RIFF"u8)
            && header.AsSpan(8, 4).SequenceEqual("WEBP"u8)) return "webp";
        return null;
    }
}
