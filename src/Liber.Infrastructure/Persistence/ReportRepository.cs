using Liber.Application.Common;
using Liber.Application.Reports;
using Liber.Domain.Common;
using Liber.Domain.Community;
using Microsoft.EntityFrameworkCore;

namespace Liber.Infrastructure.Persistence;

internal sealed class ReportRepository(LiberDbContext db) : IReportRepository
{
    public Task<PagedResult<ReportListItem>> SearchAsync(ReportListQuery query, CancellationToken ct)
    {
        var reports = db.Reports.AsNoTracking().Where(r => !r.Book.IsDeleted);
        if (query.Status is { } status) reports = reports.Where(r => r.Status == status);
        if (query.Type is { } type) reports = reports.Where(r => r.Type == type);
        if (query.Search.NullIfBlank() is { } search)
        {
            var title = SearchText.Fold(search);
            reports = reports.Where(r => r.Description.Contains(search) || r.Reporter.FullName.Contains(search) || r.Book.SearchTitle.Contains(title));
        }

        // Open reports come first, and the one that has waited longest leads them.
        return reports.OrderBy(r => r.Status == ReportStatus.Open ? 0 : 1)
            .ThenBy(r => r.Status == ReportStatus.Open ? r.CreatedUtc : DateTime.MaxValue)
            .ThenByDescending(r => r.ClosedUtc).ThenBy(r => r.Id)
            .Select(r => new ReportListItem(
                r.Id, new ReportedBook(r.BookId, r.Book.Slug, r.Book.Title, r.Book.CoverKey, r.Book.IsHidden),
                r.Type, r.Description, r.Reporter.FullName, r.Status, r.CreatedUtc, r.ClosedBy!.FullName, r.ClosedUtc, r.Note))
            .ToPageAsync(query, ct);
    }

    public Task<bool> HasOpenAsync(Guid bookId, Guid reporterId, ReportType type, CancellationToken ct) =>
        db.Reports.AnyAsync(r => r.BookId == bookId && r.ReporterId == reporterId && r.Type == type && r.Status == ReportStatus.Open, ct);

    public Task<Report?> FindAsync(Guid id, CancellationToken ct) => db.Reports.SingleOrDefaultAsync(r => r.Id == id, ct);

    public void Add(Report report) => db.Reports.Add(report);
}
