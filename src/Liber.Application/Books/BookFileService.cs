using Liber.Application.Common;

namespace Liber.Application.Books;

public sealed record StoredPdf(string Key, string Title, bool IsPublic);

public sealed record DownloadedPdf(Stream Content, string FileName);

/// <summary>Opens the PDF for a reader who may see it. Everyone else gets the same answer as for a missing book.</summary>
public interface IBookFileService
{
    Task<Result<Stream>> OpenAsync(Guid bookId, Guid userId, bool isStaff, CancellationToken ct);

    /// <summary>Opens the PDF to be kept by the reader and counts the reader once.</summary>
    Task<Result<DownloadedPdf>> DownloadAsync(Guid bookId, Guid userId, bool isStaff, CancellationToken ct);
}

public sealed class BookFileService(IBookRepository repository, IFileStorage storage, IUnitOfWork unitOfWork, TimeProvider clock)
    : IBookFileService
{
    public async Task<Result<Stream>> OpenAsync(Guid bookId, Guid userId, bool isStaff, CancellationToken ct)
    {
        var pdf = await repository.GetReadablePdfAsync(bookId, userId, isStaff, ct);
        return pdf is null ? Errors.Books.NotFound : Open(pdf);
    }

    public async Task<Result<DownloadedPdf>> DownloadAsync(Guid bookId, Guid userId, bool isStaff, CancellationToken ct)
    {
        var pdf = await repository.GetReadablePdfAsync(bookId, userId, isStaff, ct);
        if (pdf is null) return Errors.Books.NotFound;
        var file = Open(pdf);
        if (!file.IsSuccess) return file.Error!;

        if (pdf.IsPublic) await CountAsync(bookId, userId, ct);
        return new DownloadedPdf(file.Value, $"{pdf.Title}.pdf");
    }

    private Task CountAsync(Guid bookId, Guid userId, CancellationToken ct) => unitOfWork.InTransactionAsync(async () =>
    {
        await repository.CountDownloadAsync(bookId, userId, clock.GetUtcNow().UtcDateTime, ct);
        return Result.Success();
    }, ct);

    private Result<Stream> Open(StoredPdf pdf) =>
        storage.OpenRead(StorageFolders.Books, pdf.Key) is { } stream ? stream : Errors.Files.NotFound;
}
