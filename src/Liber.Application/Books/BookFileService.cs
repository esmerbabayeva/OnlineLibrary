using Liber.Application.Common;

namespace Liber.Application.Books;

public interface IBookFileService
{
    /// <summary>Opens the PDF for a reader who may see it. Everyone else gets the same answer as for a missing book.</summary>
    Task<Result<Stream>> OpenAsync(Guid bookId, Guid userId, bool isStaff, CancellationToken ct);
}

public sealed class BookFileService(IBookRepository repository, IFileStorage storage) : IBookFileService
{
    public async Task<Result<Stream>> OpenAsync(Guid bookId, Guid userId, bool isStaff, CancellationToken ct)
    {
        var key = await repository.GetReadablePdfKeyAsync(bookId, userId, isStaff, ct);
        if (key is null) return Errors.Books.NotFound;
        return storage.OpenRead(StorageFolders.Books, key) is { } stream ? stream : Errors.Files.NotFound;
    }
}
