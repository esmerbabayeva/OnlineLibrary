using Liber.Application.Common;
using Liber.Infrastructure.Files;
using SkiaSharp;

namespace Liber.UnitTests;

public class SkiaImageProcessorTests
{
    private readonly SkiaImageProcessor _processor = new();

    [Fact]
    public void Wide_image_becomes_a_centered_square_webp()
    {
        using var result = _processor.CreateWebp(CreatePng(300, 100), 100, 100, ImageFit.Cover);

        using var codec = SKCodec.Create(result);
        Assert.Equal(SKEncodedImageFormat.Webp, codec.EncodedFormat);
        Assert.Equal((100, 100), (codec.Info.Width, codec.Info.Height));

        // Left third red, middle green, right blue: only the middle survives the crop.
        using var bitmap = SKBitmap.Decode(codec);
        var center = bitmap.GetPixel(50, 50);
        Assert.True(center.Green > 200 && center.Red < 60 && center.Blue < 60);
    }

    [Theory]
    [InlineData(1200, 600, 300, 150)]
    [InlineData(600, 1200, 150, 300)]
    [InlineData(90, 60, 90, 60)]
    public void Contained_image_keeps_its_shape_and_is_never_enlarged(int width, int height, int expectedWidth, int expectedHeight)
    {
        using var result = _processor.CreateWebp(CreatePng(width, height), 300, 300, ImageFit.Contain);
        using var codec = SKCodec.Create(result);
        Assert.Equal((expectedWidth, expectedHeight), (codec.Info.Width, codec.Info.Height));
    }

    [Fact]
    public void Non_image_content_is_rejected() =>
        Assert.Null(_processor.CreateWebp(new MemoryStream("<script>alert(1)</script>"u8.ToArray()), 100, 100, ImageFit.Cover));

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
