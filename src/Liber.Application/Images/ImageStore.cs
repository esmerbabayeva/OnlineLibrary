using Liber.Application.Common;

namespace Liber.Application.Images;

public sealed record ImageSpec(string Folder, int Width, int Height, ImageFit Fit);

public interface IImageStore
{
    Task<Result<string>> SaveAsync(ImageSpec spec, Stream image, long size, CancellationToken ct);
    void Delete(ImageSpec spec, string? key);
}

public sealed class ImageStore(IFileStorage storage, IImageProcessor processor) : IImageStore
{
    public const long MaxBytes = 5 * 1024 * 1024;

    public async Task<Result<string>> SaveAsync(ImageSpec spec, Stream image, long size, CancellationToken ct)
    {
        if (size > MaxBytes) return Errors.Files.ImageTooLarge;

        await using var webp = processor.CreateWebp(image, spec.Width, spec.Height, spec.Fit);
        if (webp is null) return Errors.Files.ImageInvalid;

        return await storage.SaveAsync(spec.Folder, ".webp", webp, ct);
    }

    public void Delete(ImageSpec spec, string? key)
    {
        if (key is not null) storage.Delete(spec.Folder, key);
    }
}
