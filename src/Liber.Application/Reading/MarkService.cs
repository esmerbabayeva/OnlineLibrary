using Liber.Application.Books;
using Liber.Application.Common;
using Liber.Domain.Community;

namespace Liber.Application.Reading;

public interface IMarkRepository
{
    Task<BookMarks> GetAsync(Guid userId, Guid bookId, CancellationToken ct);

    /// <summary>Does nothing when the page is already marked.</summary>
    Task AddBookmarkAsync(Guid userId, Guid bookId, int page, DateTime utcNow, CancellationToken ct);
    Task RemoveBookmarkAsync(Guid userId, Guid bookId, int page, CancellationToken ct);
    Task<int> CountNotesAsync(Guid userId, Guid bookId, CancellationToken ct);
    Task<BookNote?> FindNoteAsync(Guid userId, Guid noteId, CancellationToken ct);
    void AddNote(BookNote note);
    Task<bool> RemoveNoteAsync(Guid userId, Guid noteId, CancellationToken ct);
}

/// <summary>Bookmarks and notes, seen only by the reader who made them.</summary>
public interface IMarkService
{
    Task<BookMarks> GetAsync(Guid userId, Guid bookId, CancellationToken ct);
    Task<Result> AddBookmarkAsync(Guid userId, Guid bookId, int page, CancellationToken ct);
    Task<Result> RemoveBookmarkAsync(Guid userId, Guid bookId, int page, CancellationToken ct);
    Task<Result<NoteItem>> AddNoteAsync(Guid userId, Guid bookId, AddNoteRequest request, CancellationToken ct);
    Task<Result<NoteItem>> EditNoteAsync(Guid userId, Guid noteId, EditNoteRequest request, CancellationToken ct);
    Task<Result> RemoveNoteAsync(Guid userId, Guid noteId, CancellationToken ct);
}

public sealed class MarkService(IMarkRepository marks, IBookRepository books, IUnitOfWork unitOfWork, TimeProvider clock) : IMarkService
{
    public Task<BookMarks> GetAsync(Guid userId, Guid bookId, CancellationToken ct) => marks.GetAsync(userId, bookId, ct);

    public async Task<Result> AddBookmarkAsync(Guid userId, Guid bookId, int page, CancellationToken ct)
    {
        if (await books.CheckPageAsync(bookId, page, ct) is { } error) return error;
        await marks.AddBookmarkAsync(userId, bookId, page, clock.GetUtcNow().UtcDateTime, ct);
        return Result.Success();
    }

    public async Task<Result> RemoveBookmarkAsync(Guid userId, Guid bookId, int page, CancellationToken ct)
    {
        await marks.RemoveBookmarkAsync(userId, bookId, page, ct);
        return Result.Success();
    }

    public async Task<Result<NoteItem>> AddNoteAsync(Guid userId, Guid bookId, AddNoteRequest request, CancellationToken ct)
    {
        if (await books.CheckPageAsync(bookId, request.Page, ct) is { } error) return error;
        if (await marks.CountNotesAsync(userId, bookId, ct) >= BookNote.MaxPerBook) return Errors.Notes.TooMany;

        var note = new BookNote(userId, bookId, request.Page, request.Text.Trim());
        marks.AddNote(note);
        await unitOfWork.SaveChangesAsync(ct);
        return ToItem(note);
    }

    public async Task<Result<NoteItem>> EditNoteAsync(Guid userId, Guid noteId, EditNoteRequest request, CancellationToken ct)
    {
        var note = await marks.FindNoteAsync(userId, noteId, ct);
        if (note is null) return Errors.Notes.NotFound;
        note.Text = request.Text.Trim();
        await unitOfWork.SaveChangesAsync(ct);
        return ToItem(note);
    }

    public async Task<Result> RemoveNoteAsync(Guid userId, Guid noteId, CancellationToken ct) =>
        await marks.RemoveNoteAsync(userId, noteId, ct) ? Result.Success() : Errors.Notes.NotFound;

    private static NoteItem ToItem(BookNote note) => new(note.Id, note.Page, note.Text, note.CreatedUtc, note.UpdatedUtc);
}
