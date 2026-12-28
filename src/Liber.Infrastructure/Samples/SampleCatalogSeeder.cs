using System.Security.Cryptography;
using Liber.Application.Common;
using Liber.Domain.Catalog;
using Liber.Domain.Common;
using Liber.Domain.Users;
using Liber.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Liber.Infrastructure.Samples;

/// <summary>Fills an empty catalogue for local development. Enabled by Seed:SampleData.</summary>
public sealed class SampleCatalogSeeder(
    LiberDbContext db, UserManager<AppUser> users, IFileStorage storage, TimeProvider clock, ILogger<SampleCatalogSeeder> logger)
{
    public async Task RunAsync(CancellationToken ct)
    {
        if (await db.Categories.AnyAsync(ct) || await db.Authors.AnyAsync(ct) || await db.Books.AnyAsync(ct)) return;
        if ((await users.GetUsersInRoleAsync(Roles.Admin)).FirstOrDefault() is not { } admin) return;

        var categories = SampleCatalog.Categories.Select((c, index) => (c.Key, Entity: new Category
        {
            Slug = Slug.Create(c.NameAz, c.Key), NameAz = c.NameAz, NameEn = c.NameEn, Icon = c.Icon, SortOrder = (index + 1) * 10
        })).ToDictionary(c => c.Key, c => c.Entity);

        var authors = SampleCatalog.Authors.ToDictionary(a => a.Key, a => new Author(
            Slug.Create(a.Name, a.Key), new AuthorInfo(a.Name, a.BioAz, a.BioEn, a.Country, a.Birth, a.Death), isApproved: true));

        db.Categories.AddRange(categories.Values);
        db.Authors.AddRange(authors.Values);
        await db.SaveChangesAsync(ct);

        await AddBooksAsync(categories, authors, admin.Id, ct);
        logger.LogInformation("Added {Count} sample books", SampleCatalog.Books.Length);
    }

    private async Task AddBooksAsync(
        Dictionary<string, Category> categories, Dictionary<string, Author> authors, Guid uploaderId, CancellationToken ct)
    {
        var artist = new SampleArtist();
        var now = clock.GetUtcNow().UtcDateTime;
        var slugs = new HashSet<string>();

        for (var index = 0; index < SampleCatalog.Books.Length; index++)
        {
            var sample = SampleCatalog.Books[index];
            var bookAuthors = sample.AuthorKeys.Split(',').Select(key => authors[key]).ToList();
            var authorLine = string.Join(", ", bookAuthors.Select(a => a.FullName));

            await using var cover = artist.DrawCover(sample.Title, authorLine, index);
            var coverKey = await storage.SaveAsync(StorageFolders.Covers, ".webp", cover, ct);
            var pdf = await SavePdfAsync(artist, sample.Title, authorLine, pages: 8 + index % 7 * 4, ct);

            var slug = Slug.MakeUnique(Slug.Create(sample.Title, "kitab"), slugs);
            slugs.Add(slug);

            var info = new BookInfo(sample.Title, sample.Description, categories[sample.CategoryKey].Id, sample.Language, sample.Year,
                bookAuthors.Select(a => a.Id).ToList());
            var book = new Book(slug, info, pdf, coverKey, uploaderId, now);
            // A shuffled but repeatable order, so "newest" does not simply repeat the list above.
            book.Approve(uploaderId, now.AddHours(-(index * 11 % SampleCatalog.Books.Length + 1)));
            db.Books.Add(book);
            db.Entry(book.Stats).Property(s => s.DownloadCount).CurrentValue = sample.Downloads;
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task<PdfFile> SavePdfAsync(SampleArtist artist, string title, string author, int pages, CancellationToken ct)
    {
        await using var pdf = artist.WritePdf(title, author, pages);
        var hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(pdf, ct));
        pdf.Position = 0;
        return new PdfFile(await storage.SaveAsync(StorageFolders.Books, ".pdf", pdf, ct), pdf.Length, hash, pages);
    }
}
