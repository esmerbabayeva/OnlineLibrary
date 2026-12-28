using Liber.Infrastructure.Files;
using SkiaSharp;

namespace Liber.UnitTests;

public class SkiaImageProcessorTests
{
    private readonly SkiaImageProcessor _processor = new();

    [Fact]
    public void Wide_image_becomes_a_centered_square_webp()
    {
        using var result = _processor.CreateSquareWebp(CreatePng(300, 100), 100);

        using var codec = SKCodec.Create(result);
        Assert.Equal(SKEncodedImageFormat.Webp, codec.EncodedFormat);
        Assert.Equal((100, 100), (codec.Info.Width, codec.Info.Height));

        // Left third red, middle green, right blue: only the middle survives the crop.
        using var bitmap = SKBitmap.Decode(codec);
        var center = bitmap.GetPixel(50, 50);
        Assert.True(center.Green > 200 && center.Red < 60 && center.Blue < 60);
    }

    [Fact]
    public void Non_image_content_is_rejected() =>
        Assert.Null(_processor.CreateSquareWebp(new MemoryStream("<script>alert(1)</script>"u8.ToArray()), 100));

    private static MemoryStream CreatePng(int width, int height)
    {
        using var surface = SKSurface.Create(new SKImageInfo(width, height));
        SKColor[] colors = [new(255, 0, 0), new(0, 255, 0), new(0, 0, 255)];
        for (var i = 0; i < 3; i++)
        {
            using var paint = new SKPaint { Color = colors[i] };
            surface.Canvas.DrawRect(i * width / 3f, 0, width / 3f, height, paint);
        }
        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return new MemoryStream(data.ToArray());
    }
}
