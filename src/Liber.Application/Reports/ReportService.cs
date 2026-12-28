using Liber.Application.Books;
using Liber.Application.Common;
using Liber.Domain.Community;
using Microsoft.Extensions.Logging;

namespace Liber.Application.Reports;

public interface IReportRepository
{
    Task<PagedResult<ReportListItem>> SearchAsync(ReportListQuery query, CancellationToken ct);
    Task<bool> HasOpenAsync(Guid bookId, Guid reporterId, ReportType type, CancellationToken ct);
    Task<Report?> FindAsync(Guid id, CancellationToken ct);
    void Add(Report report);
}

public interface IReportService
{
    Task<Result> CreateAsync(Guid userId, Guid bookId, CreateReportRequest request, CancellationToken ct);
    Task<PagedResult<ReportListItem>> SearchAsync(ReportListQuery query, CancellationToken ct);
    Task<Result> CloseAsync(Guid actorId, Guid id, CloseReportRequest request, CancellationToken ct);
}

public sealed class ReportService(
    IReportRepository reports, IBookRepository books, IUnitOfWork unitOfWork, TimeProvider clock, ILogger<ReportService> logger) : IReportService
{
    public async Task<Result> CreateAsync(Guid userId, Guid bookId, CreateReportRequest request, CancellationToken ct)
    {
        var type = request.Type!.Value;
        if (!await books.IsPublicAsync(bookId, ct)) return Errors.Books.NotFound;
        if (await reports.HasOpenAsync(bookId, userId, type, ct)) return Errors.Reports.AlreadySent;

        reports.Add(new Report(bookId, userId, type, request.Description.Trim()));
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    public Task<PagedResult<ReportListItem>> SearchAsync(ReportListQuery query, CancellationToken ct) => reports.SearchAsync(query, ct);

    public async Task<Result> CloseAsync(Guid actorId, Guid id, CloseReportRequest request, CancellationToken ct)
    {
        var report = await reports.FindAsync(id, ct);
        if (report is null) return Errors.Reports.NotFound;
        if (report.Status is not ReportStatus.Open) return Errors.Reports.AlreadyClosed;

        report.Close(request.Outcome, actorId, request.Note.NullIfBlank(), clock.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("User {ActorId} closed report {ReportId} as {Outcome}", actorId, id, request.Outcome);
        return Result.Success();
    }
}
