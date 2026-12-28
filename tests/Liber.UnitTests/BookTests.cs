using Liber.Domain.Catalog;

namespace Liber.UnitTests;

public class BookTests
{
    private static readonly Guid First = Guid.NewGuid(), Second = Guid.NewGuid(), Third = Guid.NewGuid(), Moderator = Guid.NewGuid();

    private static BookInfo Info(params Guid[] authors) => new("Əli və Nino", "Təsvir", Guid.NewGuid(), "az", 1937, authors);

    private static Book Create(params Guid[] authors) =>
        new("eli-ve-nino", Info(authors), new PdfFile("a.pdf", 1, "hash", 1), "a.webp", Guid.NewGuid(), DateTime.UtcNow);

    [Fact]
    public void New_book_waits_for_approval()
    {
        var book = Create(First);
        Assert.Equal(BookStatus.Pending, book.Status);
        Assert.False(Book.IsPublic.Compile()(book));

        book.Approve(Moderator, DateTime.UtcNow);
        Assert.True(Book.IsPublic.Compile()(book));
    }

    [Fact]
    public void Rejected_book_returns_to_the_queue_after_a_correction()
    {
        var book = Create(First);
        book.Reject(Moderator, "Səhifələr çatmır", DateTime.UtcNow);
        Assert.Equal((BookStatus.Rejected, "Səhifələr çatmır"), (book.Status, book.RejectionReason));

        book.Resubmit(DateTime.UtcNow);
        Assert.Equal((BookStatus.Pending, null), (book.Status, book.RejectionReason));
        Assert.Equal(
            [ModerationAction.Submitted, ModerationAction.Rejected, ModerationAction.Resubmitted], book.History.Select(h => h.Action));
    }

    [Fact]
    public void Correcting_a_waiting_book_adds_nothing_to_its_history()
    {
        var book = Create(First);
        book.Resubmit(DateTime.UtcNow);
        Assert.Single(book.History);
    }

    [Fact]
    public void Only_a_waiting_book_is_reviewed_and_an_approved_one_is_closed_to_its_uploader()
    {
        var book = Create(First);
        book.Approve(Moderator, DateTime.UtcNow);
        Assert.False(book.IsEditableByUploader);
        Assert.Throws<InvalidOperationException>(() => book.Approve(Moderator, DateTime.UtcNow));
        Assert.Throws<InvalidOperationException>(() => book.Reject(Moderator, "Səbəb", DateTime.UtcNow));
        Assert.Throws<InvalidOperationException>(() => book.Resubmit(DateTime.UtcNow));
    }

    [Fact]
    public void Only_a_published_book_is_hidden_and_it_can_return()
    {
        var book = Create(First);
        Assert.Throws<InvalidOperationException>(() => book.Hide(Moderator, "Şikayət", DateTime.UtcNow));

        book.Approve(Moderator, DateTime.UtcNow);
        book.Hide(Moderator, "Şikayət", DateTime.UtcNow);
        Assert.False(Book.IsPublic.Compile()(book));
        Assert.Equal("Şikayət", book.HiddenReason);
        Assert.Throws<InvalidOperationException>(() => book.Hide(Moderator, "Şikayət", DateTime.UtcNow));

        book.Unhide(Moderator, DateTime.UtcNow);
        Assert.True(Book.IsPublic.Compile()(book));
        Assert.Null(book.HiddenReason);
        Assert.Throws<InvalidOperationException>(() => book.Unhide(Moderator, DateTime.UtcNow));
        Assert.Equal([ModerationAction.Hidden, ModerationAction.Unhidden], book.History.Select(h => h.Action).TakeLast(2));
    }

    [Fact]
    public void Changing_authors_keeps_the_given_order()
    {
        var book = Create(First, Second);
        book.Update(Info(Third, First));
        Assert.Equal([Third, First], book.Authors.OrderBy(a => a.SortOrder).Select(a => a.AuthorId));
    }

    [Fact]
    public void Search_title_follows_the_title() => Assert.Equal("eli ve nino", Create(First).SearchTitle);
}
