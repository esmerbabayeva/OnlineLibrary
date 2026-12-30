using System.Security.Cryptography;
using Liber.Domain.Catalog;
using Liber.Domain.Common;
using Liber.Infrastructure.Persistence;
using Liber.Application.Common;
using Liber.Tests;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Liber.IntegrationTests;

internal static class TestBooks
{
    private static readonly PartialDate Unknown = new(null, null, null);

    /// <summary>For books without a real file: two books cannot share one PDF.</summary>
    public static string NewHash() => $"{Guid.NewGuid():N}{Guid.NewGuid():N}";

    /// <summary>Adds an approved book with a real PDF behind it, by default with an author and a category of its own.</summary>
    public static Task<Book> AddPublishedBookAsync(
        this LiberApiFactory api, string title = "Sınaq kitabı", Guid? categoryId = null, Guid? authorId = null, string language = "az") =>
        api.AddBookAsync(title, categoryId, authorId, language, null);

    /// <summary>Adds a book that waits for the decision of the staff.</summary>
    public static Task<Book> AddPendingBookAsync(this LiberApiFactory api, Guid uploaderId, Guid? authorId = null) =>
        api.AddBookAsync("Gözləyən kitab", null, authorId, "az", uploaderId);

    private static async Task<Book> AddBookAsync(
        this LiberApiFactory api, string title, Guid? categoryId, Guid? authorId, string language, Guid? waitingFrom)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LiberDbContext>();
        var storage = scope.ServiceProvider.GetRequiredService<IFileStorage>();
        var mark = Guid.NewGuid().ToString("N")[..8];

        var category = db.Categories.Add(new Category { Slug = $"c-{mark}", NameAz = $"Bölmə {mark}", NameEn = $"Section {mark}", Icon = "book-open" }).Entity;
        var author = db.Authors.Add(new Author($"a-{mark}", new AuthorInfo($"Müəllif {mark}", null, null, null, Unknown, Unknown), true)).Entity;
        await db.SaveChangesAsync();

        var pdf = TestPdf.Create(pages: 2, note: mark);
        var key = await storage.SaveAsync(StorageFolders.Books, ".pdf", new MemoryStream(pdf), CancellationToken.None);
        var admin = await db.Users.Where(u => u.Email == LiberApiFactory.AdminEmail).Select(u => u.Id).SingleAsync();
        var book = new Book($"b-{mark}", new BookInfo($"{title} {mark}", "Təsvir", categoryId ?? category.Id, language, 1990, [authorId ?? author.Id]),
            new PdfFile(key, pdf.Length, Convert.ToHexStringLower(SHA256.HashData(pdf)), 2), "x.webp", waitingFrom ?? admin, DateTime.UtcNow);
        if (waitingFrom is null) book.Approve(admin, DateTime.UtcNow);
        db.Books.Add(book);
        await db.SaveChangesAsync();
        return book;
    }

    public static async Task ChangeBookAsync(this LiberApiFactory api, Guid id, Action<Book> change)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LiberDbContext>();
        change(await db.Books.SingleAsync(b => b.Id == id));
        await db.SaveChangesAsync();
    }
}
