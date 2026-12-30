using System.Text;

namespace Liber.Tests;

/// <summary>Builds small but well-formed PDF files.</summary>
public static class TestPdf
{
    public static byte[] Create(int pages = 1, bool needsPassword = false, string note = "")
    {
        var kids = string.Join(' ', Enumerable.Range(0, pages).Select(i => $"{3 + i} 0 R"));
        List<string> objects =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            $"<< /Type /Pages /Kids [{kids}] /Count {pages} >>",
            .. Enumerable.Repeat("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 300 400] /Resources << >> >>", pages)
        ];
        // The password hashes are arbitrary, so no password opens the file, the empty one included.
        if (needsPassword)
            objects.Add($"<< /Filter /Standard /V 1 /R 2 /Length 40 /P -44 /O <{new string('1', 64)}> /U <{new string('2', 64)}> >>");
        return Write(objects, needsPassword, note);
    }

    /// <summary>A chain of page folders, each inside the previous one. Walking it by recursion uses up the stack.</summary>
    public static byte[] CreateDeep(int levels) => Write(
    [
        "<< /Type /Catalog /Pages 2 0 R >>",
        .. Enumerable.Range(3, levels).Select(next => $"<< /Type /Pages /Kids [{next} 0 R] /Count 1 >>"),
        $"<< /Type /Page /Parent {levels + 1} 0 R /MediaBox [0 0 300 400] >>"
    ]);

    /// <summary>Page folders that lead back to the first one. A parser that does not notice it fills the memory.</summary>
    public static byte[] CreateRing(int folders) => Write(
    [
        "<< /Type /Catalog /Pages 2 0 R >>",
        .. Enumerable.Range(0, folders).Select(i => $"<< /Type /Pages /Kids [{2 + (i + 1) % folders} 0 R] /Count 1 >>")
    ]);

    private static byte[] Write(IReadOnlyList<string> objects, bool needsPassword = false, string note = "")
    {
        var pdf = new StringBuilder($"%PDF-1.4\n%{note}\n");
        var offsets = new List<int>();
        for (var number = 1; number <= objects.Count; number++)
        {
            offsets.Add(pdf.Length);
            pdf.Append($"{number} 0 obj\n{objects[number - 1]}\nendobj\n");
        }

        var table = pdf.Length;
        pdf.Append($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets) pdf.Append($"{offset:D10} 00000 n \n");
        var encrypt = needsPassword ? $" /Encrypt {objects.Count} 0 R /ID [<{new string('3', 32)}> <{new string('3', 32)}>]" : "";
        pdf.Append($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R{encrypt} >>\nstartxref\n{table}\n%%EOF");
        return Encoding.ASCII.GetBytes(pdf.ToString());
    }
}
