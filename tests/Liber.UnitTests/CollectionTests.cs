using Liber.Domain.Community;

namespace Liber.UnitTests;

public class CollectionTests
{
    private static readonly Guid First = Guid.NewGuid(), Second = Guid.NewGuid(), Third = Guid.NewGuid(), Unknown = Guid.NewGuid();

    private static Collection Create(params Guid[] books)
    {
        var collection = new Collection(Guid.NewGuid(), "yay-oxusu", "Yay oxusu", null, isPublic: false);
        foreach (var book in books) collection.Add(book);
        return collection;
    }

    private static IEnumerable<Guid> InOrder(Collection collection) => collection.Books.OrderBy(b => b.SortOrder).Select(b => b.BookId);

    [Fact]
    public void Book_comes_last_and_only_once()
    {
        var collection = Create(First, Second, First);
        Assert.Equal([First, Second], InOrder(collection));

        collection.Remove(First);
        collection.Add(First);
        Assert.Equal([Second, First], InOrder(collection));
    }

    [Fact]
    public void Full_collection_accepts_no_more_books()
    {
        var collection = Create([.. Enumerable.Range(0, Collection.MaxBooks).Select(_ => Guid.NewGuid())]);
        Assert.Throws<InvalidOperationException>(() => collection.Add(First));
    }

    [Fact]
    public void Books_follow_the_given_order_and_unnamed_ones_stay_at_the_end()
    {
        var collection = Create(First, Second, Third);
        collection.Arrange([Third, Unknown, Third]);
        Assert.Equal([Third, First, Second], InOrder(collection));
        Assert.Equal([0, 1, 2], collection.Books.Select(b => b.SortOrder).Order());
    }

    [Fact]
    public void Search_title_follows_the_title()
    {
        var collection = Create();
        collection.Update("Şəhər və şeir", "Təsvir", isPublic: true);
        Assert.Equal(("seher ve seir", true), (collection.SearchTitle, collection.IsPublic));
    }
}
