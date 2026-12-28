using Liber.Domain.Catalog;
using Liber.Domain.Common;
using Liber.Domain.Users;

namespace Liber.Domain.Community;

public enum ReportType : byte
{
    Copyright = 1,
    WrongInfo = 2,
    BrokenFile = 3
}

public enum ReportStatus : byte
{
    Open = 1,
    Resolved = 2,
    Dismissed = 3
}

public sealed class Report : BaseEntity
{
    private Report() { }

    public Report(Guid bookId, Guid reporterId, ReportType type, string description)
    {
        BookId = bookId;
        ReporterId = reporterId;
        Type = type;
        Description = description;
    }

    public Guid BookId { get; private set; }
    public Book Book { get; private set; } = null!;
    public Guid ReporterId { get; private set; }
    public AppUser Reporter { get; private set; } = null!;
    public ReportType Type { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public ReportStatus Status { get; private set; } = ReportStatus.Open;
    public Guid? ClosedById { get; private set; }
    public AppUser? ClosedBy { get; private set; }
    public DateTime? ClosedUtc { get; private set; }
    public string? Note { get; private set; }

    public void Close(ReportStatus outcome, Guid actorId, string? note, DateTime utcNow)
    {
        if (outcome is ReportStatus.Open) throw new ArgumentOutOfRangeException(nameof(outcome));
        if (Status is not ReportStatus.Open) throw new InvalidOperationException($"The report is already {Status}.");
        Status = outcome;
        ClosedById = actorId;
        ClosedUtc = utcNow;
        Note = note;
    }
}
