using Liber.Application.Common;

namespace Liber.Application.Images;

public sealed record ImageSpec(string Folder, int Width, int Height, ImageFit Fit);

public interface IImageStore
{
    Task<Result<string>> SaveAsync(ImageSpec spec, Stream image, long size, CancellationToken ct);
    /// <summary>Saves the same image under a new address, or returns null when its file is missing.</summary>
    Task<string?> CopyAsync(ImageSpec spec, string key, CancellationToken ct);
    void Delete(ImageSpec spec, string? key);
}

public sealed class ImageStore(IFileStorage storage, IImageProcessor processor) : IImageStore
{
    public const long MaxBytes = 5 * 1024 * 1024;

    // A small file can hold 8000 x 8000 pixels, which take 244 MB while the image is converted.
    private static readonly SemaphoreSlim ConversionSlots = new(2);

    public async Task<Result<string>> SaveAsync(ImageSpec spec, Stream image, long size, CancellationToken ct)
    {
        if (size > MaxBytes) return Errors.Files.ImageTooLarge;

        await using var webp = await ConvertAsync(spec, image, ct);
        if (webp is null) return Errors.Files.ImageInvalid;

        return await storage.SaveAsync(spec.Folder, ".webp", webp, ct);
    }

    public async Task<string?> CopyAsync(ImageSpec spec, string key, CancellationToken ct)
    {
        await using var image = storage.OpenRead(spec.Folder, key);
        return image is null ? null : await storage.SaveAsync(spec.Folder, ".webp", image, ct);
    }

    public void Delete(ImageSpec spec, string? key)
    {
        if (key is not null) storage.Delete(spec.Folder, key);
    }

    private async Task<Stream?> ConvertAsync(ImageSpec spec, Stream image, CancellationToken ct)
    {
        await ConversionSlots.WaitAsync(ct);
        try
        {
            return processor.CreateWebp(image, spec.Width, spec.Height, spec.Fit);
        }
        finally
        {
            ConversionSlots.Release();
        }
    }
}
