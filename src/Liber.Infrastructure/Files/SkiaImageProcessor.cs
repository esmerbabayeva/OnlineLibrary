using Liber.Application.Common;
using SkiaSharp;

namespace Liber.Infrastructure.Files;

public sealed class SkiaImageProcessor : IImageProcessor
{
    private const int MaxDimension = 8000;
    private const int WebpQuality = 85;

    public Stream? CreateSquareWebp(Stream source, int size)
    {
        using var codec = SKCodec.Create(source);
        if (codec is null || !IsSupported(codec)) return null;

        using var bitmap = SKBitmap.Decode(codec);
        if (bitmap is null) return null;

        using var surface = SKSurface.Create(new SKImageInfo(size, size));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);
        canvas.Translate(size / 2f, size / 2f);
        ApplyOrientation(canvas, codec.EncodedOrigin);

        var scale = (float)size / Math.Min(bitmap.Width, bitmap.Height);
        canvas.Scale(scale);
        using var image = SKImage.FromBitmap(bitmap);
        canvas.DrawImage(image, -bitmap.Width / 2f, -bitmap.Height / 2f,
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

        using var snapshot = surface.Snapshot();
        using var encoded = snapshot.Encode(SKEncodedImageFormat.Webp, WebpQuality);
        return new MemoryStream(encoded.ToArray());
    }

    private static bool IsSupported(SKCodec codec) =>
        codec.EncodedFormat is SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp
        && codec.Info is { Width: > 0 and <= MaxDimension, Height: > 0 and <= MaxDimension };

    // Phone photos are often stored sideways with an EXIF orientation flag.
    private static void ApplyOrientation(SKCanvas canvas, SKEncodedOrigin origin)
    {
        var (degrees, mirrored) = origin switch
        {
            SKEncodedOrigin.TopRight => (0, true),
            SKEncodedOrigin.BottomRight => (180, false),
            SKEncodedOrigin.BottomLeft => (180, true),
            SKEncodedOrigin.LeftTop => (90, true),
            SKEncodedOrigin.RightTop => (90, false),
            SKEncodedOrigin.RightBottom => (270, true),
            SKEncodedOrigin.LeftBottom => (270, false),
            _ => (0, false)
        };
        if (mirrored) canvas.Scale(-1, 1);
        canvas.RotateDegrees(degrees);
    }
}
