using Liber.Application.Reading;
using Liber.Domain.Community;
using Microsoft.EntityFrameworkCore;

namespace Liber.Infrastructure.Persistence;

internal sealed class MarkRepository(LiberDbContext db) : IMarkRepository
{
    public async Task<BookMarks> GetAsync(Guid userId, Guid bookId, CancellationToken ct) => new(
        await db.Bookmarks.Where(m => m.UserId == userId && m.BookId == bookId).OrderBy(m => m.Page).Select(m => m.Page).ToListAsync(ct),
        await db.BookNotes.Where(n => n.UserId == userId && n.BookId == bookId).OrderBy(n => n.Page).ThenBy(n => n.CreatedUtc)
            .Select(n => new NoteItem(n.Id, n.Page, n.Text, n.CreatedUtc, n.UpdatedUtc)).ToListAsync(ct));

    public Task AddBookmarkAsync(Guid userId, Guid bookId, int page, DateTime utcNow, CancellationToken ct) => db.Database.ExecuteSqlAsync($"""
        INSERT INTO Bookmarks (UserId, BookId, Page, CreatedUtc)
        SELECT {userId}, {bookId}, {page}, {utcNow}
        WHERE NOT EXISTS (SELECT 1 FROM Bookmarks WITH (UPDLOCK, HOLDLOCK) WHERE UserId = {userId} AND BookId = {bookId} AND Page = {page})
        """, ct);

    public Task RemoveBookmarkAsync(Guid userId, Guid bookId, int page, CancellationToken ct) =>
        db.Bookmarks.Where(m => m.UserId == userId && m.BookId == bookId && m.Page == page).ExecuteDeleteAsync(ct);

    public Task<int> CountNotesAsync(Guid userId, Guid bookId, CancellationToken ct) =>
        db.BookNotes.CountAsync(n => n.UserId == userId && n.BookId == bookId, ct);

    public Task<BookNote?> FindNoteAsync(Guid userId, Guid noteId, CancellationToken ct) =>
        db.BookNotes.SingleOrDefaultAsync(n => n.Id == noteId && n.UserId == userId, ct);

    public void AddNote(BookNote note) => db.BookNotes.Add(note);

    public async Task<bool> RemoveNoteAsync(Guid userId, Guid noteId, CancellationToken ct) =>
        await db.BookNotes.Where(n => n.Id == noteId && n.UserId == userId).ExecuteDeleteAsync(ct) > 0;
}
