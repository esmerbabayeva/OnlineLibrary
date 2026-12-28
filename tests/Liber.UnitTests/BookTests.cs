using Liber.Domain.Catalog;

namespace Liber.UnitTests;

public class BookTests
{
    private static readonly Guid First = Guid.NewGuid(), Second = Guid.NewGuid(), Third = Guid.NewGuid();

    private static BookInfo Info(params Guid[] authors) => new("Əli və Nino", "Təsvir", Guid.NewGuid(), "az", 1937, authors);

    private static Book Create(params Guid[] authors) =>
        new("eli-ve-nino", Info(authors), new PdfFile("a.pdf", 1, "hash", 1), "a.webp", Guid.NewGuid(), DateTime.UtcNow);

    [Fact]
    public void New_book_waits_for_approval()
    {
        var book = Create(First);
        Assert.Equal(BookStatus.Pending, book.Status);
        Assert.False(Book.IsPublic.Compile()(book));

        book.Approve(DateTime.UtcNow);
        Assert.True(Book.IsPublic.Compile()(book));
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
