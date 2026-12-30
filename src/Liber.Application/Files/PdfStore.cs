using System.Security.Cryptography;
using Liber.Application.Common;
using Liber.Domain.Catalog;

namespace Liber.Application.Files;

public sealed record UploadedFile(Stream Content, long Size, string FileName, string? ContentType);

public enum PdfProblem
{
    Damaged,
    Encrypted
}

public sealed record PdfInspection(int PageCount, PdfProblem? Problem = null);

public interface IPdfInspector
{
    Task<PdfInspection> InspectAsync(Stream pdf, CancellationToken ct);
}

public interface IPdfStore
{
    /// <summary>Checks the file from the outside in, cheapest checks first, and saves it only when all of them pass.</summary>
    Task<Result<PdfFile>> SaveAsync(UploadedFile file, CancellationToken ct);
    void Delete(string key);
}

public sealed class PdfStore(IFileStorage storage, IPdfInspector inspector) : IPdfStore
{
    public const long MaxBytes = 50 * 1024 * 1024;

    // Readers accept a few stray bytes before the signature, and so do real books found on the web.
    private const int SignatureSearchBytes = 1024;

    public async Task<Result<PdfFile>> SaveAsync(UploadedFile file, CancellationToken ct)
    {
        if (file.Size > MaxBytes) return Errors.Files.PdfTooLarge;
        if (!HasPdfName(file) || !await HasSignatureAsync(file.Content, ct)) return Errors.Files.PdfInvalid;

        file.Content.Position = 0;
        var inspection = await inspector.InspectAsync(file.Content, ct);
        if (inspection.Problem is { } problem)
            return problem is PdfProblem.Encrypted ? Errors.Files.PdfEncrypted : Errors.Files.PdfDamaged;

        file.Content.Position = 0;
        var hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(file.Content, ct));
        file.Content.Position = 0;
        var key = await storage.SaveAsync(StorageFolders.Books, ".pdf", file.Content, ct);
        return new PdfFile(key, file.Size, hash, inspection.PageCount);
    }

    public void Delete(string key) => storage.Delete(StorageFolders.Books, key);

    private static bool HasPdfName(UploadedFile file) =>
        Path.GetExtension(file.FileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase)
        && string.Equals(file.ContentType, "application/pdf", StringComparison.OrdinalIgnoreCase);

    private static async Task<bool> HasSignatureAsync(Stream content, CancellationToken ct)
    {
        var start = new byte[SignatureSearchBytes];
        var length = await content.ReadAtLeastAsync(start, start.Length, throwOnEndOfStream: false, ct);
        return start.AsSpan(0, length).IndexOf("%PDF-"u8) >= 0;
    }
}
