using SkiaSharp;

namespace Liber.Infrastructure.Samples;

/// <summary>Draws covers and placeholder PDF files for the sample catalogue.</summary>
internal sealed class SampleArtist
{
    private const int Width = 640;
    private const int Height = 960;

    private static readonly (string Ground, string Foil)[] Palettes =
    [
        ("#7c2230", "#ecc987"), ("#1f4a40", "#e8d4a0"), ("#1f3345", "#e0b15c"), ("#d8a03f", "#4a2412"),
        ("#e9dcc0", "#8e2a38"), ("#3f2a4d", "#e7c07e"), ("#4c6472", "#f3e6c4"), ("#b5532f", "#fbe7c0")
    ];

    private readonly SKTypeface _bold = FindTypeface(SKFontStyle.Bold);
    private readonly SKTypeface _regular = FindTypeface(SKFontStyle.Normal);

    public Stream DrawCover(string title, string author, int index)
    {
        var (ground, foil) = Palettes[index % Palettes.Length];
        using var surface = SKSurface.Create(new SKImageInfo(Width, Height));
        var canvas = surface.Canvas;
        canvas.Clear(SKColor.Parse(ground));
        using var line = new SKPaint { Color = SKColor.Parse(foil), IsAntialias = true, IsStroke = true, StrokeWidth = 5 };
        using var fill = new SKPaint { Color = SKColor.Parse(foil), IsAntialias = true };

        // Shifting the pattern every eight books keeps neighbours from repeating a colour and pattern together.
        var titleTop = ((index + index / Palettes.Length) % 4) switch
        {
            0 => DrawFrame(canvas, line, fill),
            1 => DrawSun(canvas, line, fill),
            2 => DrawCarpet(canvas, line, fill),
            _ => DrawArches(canvas, line)
        };

        DrawCentered(canvas, title, _bold, 74, titleTop, 200, fill);
        DrawCentered(canvas, author, _regular, 36, Height - 150, 90, fill);

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Webp, 88);
        return new MemoryStream(data.ToArray());
    }

    public Stream WritePdf(string title, string author, int pages)
    {
        var output = new MemoryStream();
        using (var document = SKDocument.CreatePdf(output, new SKDocumentPdfMetadata { Title = title, Author = author }))
        {
            for (var page = 1; page <= pages; page++) DrawPage(document, title, author, page, pages);
            document.Close();
        }
        output.Position = 0;
        return output;
    }

    private void DrawPage(SKDocument document, string title, string author, int page, int pages)
    {
        const float width = 420, height = 595;
        var canvas = document.BeginPage(width, height);
        using var ink = new SKPaint { Color = SKColor.Parse("#22292e"), IsAntialias = true };
        using var heading = new SKFont(_bold, page == 1 ? 30 : 18);
        using var body = new SKFont(_regular, 13);

        var y = page == 1 ? 200f : 80f;
        foreach (var row in Wrap(title, heading, width - 96)) canvas.DrawText(row, 48, y += heading.Size * 1.25f, SKTextAlign.Left, heading, ink);
        if (page == 1) canvas.DrawText(author, 48, y += 30, SKTextAlign.Left, body, ink);

        y += 40;
        string[] paragraphs =
        [
            "Bu fayl Liber saytını sınamaq üçün hazırlanmış nümunədir. Kitabın mətni deyil.",
            "This file is a placeholder for testing the Liber website. It is not the text of the book.",
            $"Səhifə {page}. Oxuyucunun səhifələməsi, böyütməsi və qaldığın yeri yadda saxlaması bu səhifələrdə yoxlanılır."
        ];
        foreach (var paragraph in paragraphs)
        {
            foreach (var row in Wrap(paragraph, body, width - 96)) canvas.DrawText(row, 48, y += 20, SKTextAlign.Left, body, ink);
            y += 12;
        }

        canvas.DrawText($"{page} / {pages}", width / 2, height - 36, SKTextAlign.Center, body, ink);
        document.EndPage();
    }

    private static float DrawFrame(SKCanvas canvas, SKPaint line, SKPaint fill)
    {
        canvas.DrawRect(36, 36, Width - 72, Height - 72, line);
        canvas.DrawRect(54, 54, Width - 108, Height - 108, line);
        DrawDiamond(canvas, Width / 2f, 230, 84, line);
        DrawDiamond(canvas, Width / 2f, 230, 44, fill);
        return 400;
    }

    private static float DrawSun(SKCanvas canvas, SKPaint line, SKPaint fill)
    {
        canvas.DrawCircle(Width / 2f, 260, 92, fill);
        for (var ray = 0; ray < 24; ray++)
        {
            canvas.Save();
            canvas.RotateDegrees(ray * 15, Width / 2f, 260);
            canvas.DrawLine(Width / 2f, 142, Width / 2f, ray % 2 == 0 ? 84 : 112, line);
            canvas.Restore();
        }
        canvas.DrawLine(60, Height - 210, Width - 60, Height - 210, line);
        return 450;
    }

    private static float DrawCarpet(SKCanvas canvas, SKPaint line, SKPaint fill)
    {
        for (var row = 0; row < 4; row++)
            for (var column = 0; column < 7; column++)
            {
                var (x, y) = (column * 100 + 20f, row * 100 + 40f);
                DrawDiamond(canvas, x, y, 46, line);
                if ((row + column) % 2 == 0) DrawDiamond(canvas, x, y, 18, fill);
            }
        canvas.DrawLine(0, 408, Width, 408, line);
        canvas.DrawLine(0, 420, Width, 420, line);
        return 480;
    }

    private static float DrawArches(SKCanvas canvas, SKPaint line)
    {
        for (var arch = 0; arch < 5; arch++)
        {
            var inset = 90 + arch * 42;
            using var path = new SKPathBuilder();
            path.MoveTo(inset, 430);
            path.LineTo(inset, 250);
            path.QuadTo(inset, 110 + arch * 26, Width / 2f, 60 + arch * 40);
            path.QuadTo(Width - inset, 110 + arch * 26, Width - inset, 250);
            path.LineTo(Width - inset, 430);
            using var shape = path.Detach();
            canvas.DrawPath(shape, line);
        }
        canvas.DrawLine(60, 430, Width - 60, 430, line);
        return 480;
    }

    private static void DrawDiamond(SKCanvas canvas, float x, float y, float radius, SKPaint paint)
    {
        canvas.Save();
        canvas.RotateDegrees(45, x, y);
        var side = radius * MathF.Sqrt(2);
        canvas.DrawRect(x - side / 2, y - side / 2, side, side, paint);
        canvas.Restore();
    }

    /// <summary>Shrinks the text until all of its lines fit into the given height.</summary>
    private static void DrawCentered(SKCanvas canvas, string text, SKTypeface typeface, float size, float top, float maxHeight, SKPaint paint)
    {
        using var font = new SKFont(typeface, size);
        var rows = Wrap(text, font, Width - 150);
        while (font.Size > 20 && (rows.Count * font.Size * 1.15f > maxHeight || rows.Any(row => font.MeasureText(row) > Width - 150)))
        {
            font.Size -= 2;
            rows = Wrap(text, font, Width - 150);
        }
        foreach (var row in rows) canvas.DrawText(row, Width / 2f, top += font.Size * 1.15f, SKTextAlign.Center, font, paint);
    }

    private static List<string> Wrap(string text, SKFont font, float maxWidth)
    {
        var rows = new List<string> { string.Empty };
        foreach (var word in text.Split(' '))
        {
            var candidate = rows[^1].Length == 0 ? word : $"{rows[^1]} {word}";
            if (rows[^1].Length == 0 || font.MeasureText(candidate) <= maxWidth) rows[^1] = candidate;
            else rows.Add(word);
        }
        return rows;
    }

    private static SKTypeface FindTypeface(SKFontStyle style) =>
        new[] { "Georgia", "Cambria", "Times New Roman", "DejaVu Serif", "Noto Serif" }
            .Select(family => SKFontManager.Default.MatchFamily(family, style))
            .FirstOrDefault(typeface => typeface is not null && HasGlyphs(typeface, "Əəğşıй"))
        ?? SKTypeface.Default;

    private static bool HasGlyphs(SKTypeface typeface, string letters)
    {
        using var font = new SKFont(typeface);
        return font.ContainsGlyphs(letters);
    }
}
