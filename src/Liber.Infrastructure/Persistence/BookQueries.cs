using Liber.Application.Authors;
using Liber.Application.Books;
using Liber.Application.Categories;
using Liber.Domain.Catalog;
using Liber.Domain.Common;

namespace Liber.Infrastructure.Persistence;

internal static class BookQueries
{
    /// <summary>Every word must appear in the title or in the name of one of the authors.</summary>
    public static IQueryable<Book> MatchWords(this IQueryable<Book> books, string? search)
    {
        foreach (var word in SearchText.Words(search))
            books = books.Where(b => b.SearchTitle.Contains(word) || b.Authors.Any(l => l.Author.SearchName.Contains(word)));
        return books;
    }

    public static IQueryable<BookListItem> ToListItems(this IQueryable<Book> books) => books.Select(b => new BookListItem(
        b.Id, b.Slug, b.Title,
        b.Authors.OrderBy(l => l.SortOrder).Select(l => new AuthorRef(l.Author.Id, l.Author.Slug, l.Author.FullName)).ToList(),
        b.CoverKey, new CategoryRef(b.Category.Slug, b.Category.NameAz, b.Category.NameEn),
        b.LanguageCode, b.PublishedYear, b.Stats.RatingAverage, b.Stats.RatingCount, b.Stats.DownloadCount));
}
