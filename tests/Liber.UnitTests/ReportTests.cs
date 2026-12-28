using Liber.Domain.Community;

namespace Liber.UnitTests;

public class ReportTests
{
    private static Report Create() => new(Guid.NewGuid(), Guid.NewGuid(), ReportType.BrokenFile, "Açılmır");

    [Fact]
    public void Closing_keeps_who_when_and_why()
    {
        var (report, actor, now) = (Create(), Guid.NewGuid(), DateTime.UtcNow);
        report.Close(ReportStatus.Dismissed, actor, "Fayl açılır", now);
        Assert.Equal((ReportStatus.Dismissed, actor, now, "Fayl açılır"), (report.Status, report.ClosedById, report.ClosedUtc, report.Note));
    }

    [Fact]
    public void Report_is_closed_once_and_never_reopened()
    {
        var report = Create();
        Assert.Throws<ArgumentOutOfRangeException>(() => report.Close(ReportStatus.Open, Guid.NewGuid(), null, DateTime.UtcNow));
        report.Close(ReportStatus.Resolved, Guid.NewGuid(), null, DateTime.UtcNow);
        Assert.Throws<InvalidOperationException>(() => report.Close(ReportStatus.Dismissed, Guid.NewGuid(), null, DateTime.UtcNow));
    }
}
