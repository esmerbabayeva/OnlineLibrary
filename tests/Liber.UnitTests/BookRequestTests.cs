using Liber.Domain.Community;

namespace Liber.UnitTests;

public class BookRequestTests
{
    private static readonly DateTime Now = new(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc);

    private static BookRequest NewRequest(string title = "Əli və Nino", string? author = "Qurban Səid") => new(Guid.NewGuid(), title, author, null);

    [Fact]
    public void Same_book_written_differently_is_recognised() =>
        Assert.Equal(NewRequest().SearchKey, NewRequest("ELI VE NINO", "qurban seid").SearchKey);

    [Fact]
    public void Request_is_answered_only_once()
    {
        var (request, book, actor) = (NewRequest(), Guid.NewGuid(), Guid.NewGuid());
        request.Fulfill(book, actor, Now);
        Assert.Equal((BookRequestStatus.Fulfilled, book, actor, Now), (request.Status, request.BookId, request.AnsweredById, request.AnsweredUtc));
        Assert.Throws<InvalidOperationException>(() => request.Decline("Səbəb", actor, Now));
        Assert.Equal(BookRequestStatus.Fulfilled, request.Status);
    }

    [Fact]
    public void Open_request_gives_no_notification() =>
        Assert.Throws<InvalidOperationException>(() => Notification.RequestAnswered(NewRequest(), null, Now));
}
