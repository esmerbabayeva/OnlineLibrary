using Liber.Application.Authors;
using Liber.Application.Books;
using Liber.Application.Categories;
using Liber.Application.Common;
using Liber.Application.Files;
using Liber.Application.Images;
using Liber.Domain.Catalog;
using Liber.Domain.Common;
using Microsoft.Extensions.Logging;

namespace Liber.Application.Uploads;

public interface IUploadService
{
    Task<PagedResult<UploadListItem>> SearchAsync(Guid userId, UploadListQuery query, CancellationToken ct);
    Task<Result<UploadDetails>> GetAsync(Guid userId, Guid id, CancellationToken ct);
    Task<Result<Guid>> CreateAsync(Guid userId, UploadBookRequest request, UploadedFile? pdf, UploadedFile? cover, CancellationToken ct);
    Task<Result> UpdateAsync(Guid userId, Guid id, UploadBookRequest request, UploadedFile? pdf, UploadedFile? cover, CancellationToken ct);
    Task<Result> DeleteAsync(Guid userId, Guid id, CancellationToken ct);
}

public sealed class UploadService(
    IBookRepository books,
    ICategoryRepository categories,
    IAuthorSuggestions authors,
    IPdfStore pdfs,
    IImageStore images,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<UploadService> logger) : IUploadService
{
    private DateTime UtcNow => clock.GetUtcNow().UtcDateTime;

    public Task<PagedResult<UploadListItem>> SearchAsync(Guid userId, UploadListQuery query, CancellationToken ct) =>
        books.SearchUploadsAsync(userId, query, ct);

    public async Task<Result<UploadDetails>> GetAsync(Guid userId, Guid id, CancellationToken ct) =>
        await books.GetUploadAsync(userId, id, ct) is { } book ? book : Errors.Books.NotFound;

    public async Task<Result<Guid>> CreateAsync(
        Guid userId, UploadBookRequest request, UploadedFile? pdf, UploadedFile? cover, CancellationToken ct)
    {
        if (pdf is null) return Errors.Files.PdfRequired;
        if (cover is null) return Errors.Books.CoverRequired;
        if (await books.CountUnpublishedAsync(userId, ct) >= Book.MaxUnpublishedPerReader) return Errors.Books.UploadLimitReached;
        if (!await categories.ExistsAsync(request.CategoryId, ct)) return Errors.Books.CategoryInvalid;

        var authorIds = await authors.ResolveAsync(request.Authors, [], ct);
        if (!authorIds.IsSuccess) return authorIds.Error!;

        using var saved = new SavedFiles();
        var files = await SaveFilesAsync(pdf, cover, saved, ct);
        if (!files.IsSuccess) return files.Error!;
        if (await books.IsPdfTakenAsync(files.Value.Pdf!.Sha256, null, ct)) return Errors.Files.PdfDuplicate;

        var slug = Slug.Create(request.Title, "kitab");
        var book = new Book(
            Slug.MakeUnique(slug, await books.SlugsStartingWithAsync(slug, ct)), request.ToInfo(authorIds.Value),
            files.Value.Pdf!, files.Value.CoverKey!, userId, UtcNow);
        books.Add(book);
        await unitOfWork.SaveChangesAsync(ct);
        saved.Keep();

        logger.LogInformation("User {UserId} uploaded book {BookId} ({Bytes} bytes)", userId, book.Id, book.PdfSizeBytes);
        return book.Id;
    }

    public async Task<Result> UpdateAsync(
        Guid userId, Guid id, UploadBookRequest request, UploadedFile? pdf, UploadedFile? cover, CancellationToken ct)
    {
        var found = await FindEditableAsync(userId, id, ct);
        if (!found.IsSuccess) return found.Error!;
        var book = found.Value;
        if (book.IsStale(request.RowVersion)) return Errors.Entities.Changed;
        if (!await categories.ExistsAsync(request.CategoryId, ct)) return Errors.Books.CategoryInvalid;

        var previousAuthors = book.Authors.Select(link => link.AuthorId).ToList();
        var authorIds = await authors.ResolveAsync(request.Authors, previousAuthors, ct);
        if (!authorIds.IsSuccess) return authorIds.Error!;

        using var saved = new SavedFiles();
        var files = await SaveFilesAsync(pdf, cover, saved, ct);
        if (!files.IsSuccess) return files.Error!;
        // While this book was rejected, someone else may have sent the same file.
        if (await books.IsPdfTakenAsync(files.Value.Pdf?.Sha256 ?? book.PdfSha256, id, ct)) return Errors.Files.PdfDuplicate;

        var (oldPdf, oldCover) = (book.PdfKey, book.CoverKey);
        book.Update(request.ToInfo(authorIds.Value));
        if (files.Value.Pdf is { } newPdf) book.ReplacePdf(newPdf);
        if (files.Value.CoverKey is { } newCover) book.CoverKey = newCover;
        book.Resubmit(UtcNow);
        await unitOfWork.SaveChangesAsync(ct);
        saved.Keep();

        if (book.PdfKey != oldPdf) pdfs.Delete(oldPdf);
        if (book.CoverKey != oldCover) images.Delete(BookManagementService.Cover, oldCover);
        await authors.RemoveUnusedAsync(previousAuthors.Except(authorIds.Value).ToList(), ct);
        logger.LogInformation("User {UserId} corrected upload {BookId}", userId, id);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var found = await FindEditableAsync(userId, id, ct);
        if (!found.IsSuccess) return found.Error!;
        var book = found.Value;

        book.Delete();
        await unitOfWork.SaveChangesAsync(ct);

        // Nobody but the uploader and the staff ever saw this file, so nothing is kept of it.
        pdfs.Delete(book.PdfKey);
        images.Delete(BookManagementService.Cover, book.CoverKey);
        await authors.RemoveUnusedAsync(book.Authors.Select(link => link.AuthorId).ToList(), ct);
        logger.LogInformation("User {UserId} deleted upload {BookId}", userId, id);
        return Result.Success();
    }

    private async Task<Result<Book>> FindEditableAsync(Guid userId, Guid id, CancellationToken ct)
    {
        var book = await books.FindAsync(id, ct);
        if (book is null || book.UploadedById != userId) return Errors.Books.NotFound;
        return book.IsEditableByUploader ? book : Errors.Books.NotEditable;
    }

    private async Task<Result<(PdfFile? Pdf, string? CoverKey)>> SaveFilesAsync(
        UploadedFile? pdf, UploadedFile? cover, SavedFiles saved, CancellationToken ct)
    {
        (PdfFile? Pdf, string? CoverKey) files = (null, null);
        if (pdf is not null)
        {
            var result = await pdfs.SaveAsync(pdf, ct);
            if (!result.IsSuccess) return result.Error!;
            files.Pdf = result.Value;
            saved.Add(() => pdfs.Delete(result.Value.Key));
        }
        if (cover is not null)
        {
            var result = await images.SaveAsync(BookManagementService.Cover, cover.Content, cover.Size, ct);
            if (!result.IsSuccess) return result.Error!;
            files.CoverKey = result.Value;
            saved.Add(() => images.Delete(BookManagementService.Cover, result.Value));
        }
        return files;
    }
}
