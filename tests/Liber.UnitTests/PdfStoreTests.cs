using System.Security.Cryptography;
using Liber.Application.Common;
using Liber.Application.Files;
using Liber.Infrastructure.Files;
using Liber.Tests;
using Microsoft.Extensions.Logging.Abstractions;

namespace Liber.UnitTests;

public class PdfStoreTests
{
    private readonly MemoryStorage _storage = new();

    private async Task<Result<Domain.Catalog.PdfFile>> SaveAsync(
        byte[] bytes, string name = "kitab.pdf", string type = "application/pdf", long? size = null) =>
        await new PdfStore(_storage, new PdfPigInspector(NullLogger<PdfPigInspector>.Instance))
            .SaveAsync(new UploadedFile(new MemoryStream(bytes), size ?? bytes.Length, name, type), CancellationToken.None);

    [Fact]
    public async Task Valid_pdf_is_saved_whole_with_its_facts()
    {
        var bytes = TestPdf.Create(pages: 7);
        var pdf = (await SaveAsync(bytes)).Value;

        Assert.Equal(7, pdf.PageCount);
        Assert.Equal(bytes.Length, pdf.SizeBytes);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(bytes)), pdf.Sha256);
        Assert.Equal(bytes, _storage.Files[pdf.Key]);
    }

    [Fact]
    public async Task Few_bytes_before_the_signature_are_accepted() =>
        Assert.True((await SaveAsync([.. "\r\n"u8, .. TestPdf.Create()], "Kitab.PDF")).IsSuccess);

    [Fact]
    public async Task Everything_that_is_not_a_readable_pdf_is_refused()
    {
        var pdf = TestPdf.Create();
        byte[] png = [0x89, .. "PNG\r\n"u8, .. new byte[2000]];

        await AssertRefusedAsync("file.pdf_invalid", SaveAsync(png));
        await AssertRefusedAsync("file.pdf_invalid", SaveAsync([]));
        await AssertRefusedAsync("file.pdf_invalid", SaveAsync(pdf, name: "kitab.exe"));
        await AssertRefusedAsync("file.pdf_invalid", SaveAsync(pdf, type: "image/png"));
        await AssertRefusedAsync("file.pdf_damaged", SaveAsync("%PDF-1.7\nbu fayl yarımçıqdır"u8.ToArray()));
        await AssertRefusedAsync("file.pdf_damaged", SaveAsync(TestPdf.Create(pages: 0)));
        await AssertRefusedAsync("file.pdf_encrypted", SaveAsync(TestPdf.Create(needsPassword: true)));
    }

    [Theory]
    [InlineData(PdfStore.MaxBytes, null)]
    [InlineData(PdfStore.MaxBytes + 1, "file.pdf_too_large")]
    public async Task Limit_is_exactly_fifty_megabytes(long size, string? expectedCode) =>
        Assert.Equal(expectedCode, (await SaveAsync(TestPdf.Create(), size: size)).Error?.Code);

    private async Task AssertRefusedAsync(string code, Task<Result<Domain.Catalog.PdfFile>> saving)
    {
        Assert.Equal(code, (await saving).Error?.Code);
        Assert.Empty(_storage.Files);
    }

    private sealed class MemoryStorage : IFileStorage
    {
        public Dictionary<string, byte[]> Files { get; } = [];

        public async Task<string> SaveAsync(string folder, string extension, Stream content, CancellationToken ct)
        {
            var copy = new MemoryStream();
            await content.CopyToAsync(copy, ct);
            var key = Guid.NewGuid().ToString("N") + extension;
            Files[key] = copy.ToArray();
            return key;
        }

        public Stream? OpenRead(string folder, string key) => Files.TryGetValue(key, out var bytes) ? new MemoryStream(bytes) : null;

        public void Delete(string folder, string key) => Files.Remove(key);
    }
}
