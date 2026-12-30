using System.Linq.Expressions;
using Liber.Application.Common;
using Liber.Application.Requests;
using Liber.Domain.Catalog;
using Liber.Domain.Common;
using Liber.Domain.Community;
using Microsoft.EntityFrameworkCore;

namespace Liber.Infrastructure.Persistence;

internal sealed class BookRequestRepository(LiberDbContext db) : IBookRequestRepository
{
    public Task<PagedResult<BookRequestItem>> SearchOpenAsync(BookRequestListQuery query, CancellationToken ct) =>
        Match(query.Search).Where(r => r.Status == BookRequestStatus.Open)
            .OrderByDescending(r => r.CreatedUtc).ThenBy(r => r.Id)
            .Select(ToItem()).ToPageAsync(query, ct);

    public Task<PagedResult<BookRequestItem>> SearchOwnAsync(Guid userId, BookRequestListQuery query, CancellationToken ct) =>
        Match(query.Search).Where(r => r.RequesterId == userId)
            .OrderByDescending(r => r.CreatedUtc).ThenBy(r => r.Id)
            .Select(ToItem()).ToPageAsync(query, ct);

    public Task<PagedResult<BookRequestItem>> SearchAllAsync(ManagedBookRequestQuery query, CancellationToken ct)
    {
        var requests = Match(query.Search);
        if (query.Status is { } status) requests = requests.Where(r => r.Status == status);

        // Open requests come first, and the one that has waited longest leads them.
        return requests.OrderBy(r => r.Status == BookRequestStatus.Open ? 0 : 1)
            .ThenBy(r => r.Status == BookRequestStatus.Open ? r.CreatedUtc : DateTime.MaxValue)
            .ThenByDescending(r => r.AnsweredUtc).ThenBy(r => r.Id)
            .Select(ToItem(withNames: true)).ToPageAsync(query, ct);
    }

    public async Task<IReadOnlyList<string>> GetOpenKeysAsync(Guid userId, CancellationToken ct) =>
        await db.BookRequests.Where(r => r.RequesterId == userId && r.Status == BookRequestStatus.Open).Select(r => r.SearchKey).ToListAsync(ct);

    public Task<BookRequest?> FindAsync(Guid id, CancellationToken ct) => db.BookRequests.SingleOrDefaultAsync(r => r.Id == id, ct);

    public void Add(BookRequest request) => db.BookRequests.Add(request);

    public async Task<bool> RemoveOpenAsync(Guid userId, Guid id, CancellationToken ct) =>
        await db.BookRequests.Where(r => r.Id == id && r.RequesterId == userId && r.Status == BookRequestStatus.Open).ExecuteDeleteAsync(ct) > 0;

    private IQueryable<BookRequest> Match(string? search)
    {
        var requests = db.BookRequests.AsNoTracking();
        foreach (var word in SearchText.Words(search)) requests = requests.Where(r => r.SearchKey.Contains(word));
        return requests;
    }

    private Expression<Func<BookRequest, BookRequestItem>> ToItem(bool withNames = false)
    {
        var visible = db.Books.Where(Book.IsPublic);
        return r => new BookRequestItem(
            r.Id, r.Title, r.AuthorName, r.Note, r.Status, r.CreatedUtc,
            visible.Where(b => b.Id == r.BookId).Select(b => new RequestedBook(b.Slug, b.Title, b.CoverKey)).FirstOrDefault(),
            r.Reason, r.AnsweredUtc, withNames ? r.Requester.FullName : null, withNames ? r.AnsweredBy!.FullName : null);
    }
}
