using Liber.Domain.Catalog;
using Liber.Domain.Common;
using Liber.Domain.Users;

namespace Liber.Domain.Community;

/// <summary>A reader's own selection of books. It is removed for good when the reader deletes it.</summary>
public sealed class Collection : BaseEntity
{
    public const int MaxPerReader = 100;
    public const int MaxBooks = 100;

    private readonly List<CollectionBook> _books = [];

    private Collection() { }

    public Collection(Guid ownerId, string slug, string title, string? description, bool isPublic)
    {
        OwnerId = ownerId;
        Slug = slug;
        Update(title, description, isPublic);
    }

    public Guid OwnerId { get; private set; }
    public AppUser Owner { get; private set; } = null!;
    public string Slug { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string SearchTitle { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsPublic { get; private set; }

    public IReadOnlyCollection<CollectionBook> Books => _books;

    public void Update(string title, string? description, bool isPublic)
    {
        Title = title;
        SearchTitle = SearchText.Fold(title);
        Description = description;
        IsPublic = isPublic;
    }

    public bool Contains(Guid bookId) => _books.Exists(b => b.BookId == bookId);

    /// <summary>Puts the book last. A book is in a collection only once.</summary>
    public void Add(Guid bookId)
    {
        if (Contains(bookId)) return;
        if (_books.Count >= MaxBooks) throw new InvalidOperationException("The collection is full.");
        _books.Add(new CollectionBook { BookId = bookId, SortOrder = _books.Count == 0 ? 0 : _books.Max(b => b.SortOrder) + 1 });
    }

    public void Remove(Guid bookId) => _books.RemoveAll(b => b.BookId == bookId);

    /// <summary>Books the caller does not name, such as hidden ones, keep their order at the end.</summary>
    public void Arrange(IReadOnlyList<Guid> bookIds)
    {
        var places = bookIds.Distinct().Select((id, index) => (id, index)).ToDictionary(x => x.id, x => x.index);
        var next = 0;
        foreach (var book in _books.OrderBy(b => places.GetValueOrDefault(b.BookId, int.MaxValue)).ThenBy(b => b.SortOrder).ToList())
            book.SortOrder = next++;
    }
}

public sealed class CollectionBook
{
    public Guid CollectionId { get; init; }
    public Guid BookId { get; init; }
    public Book Book { get; init; } = null!;
    public int SortOrder { get; set; }
}
