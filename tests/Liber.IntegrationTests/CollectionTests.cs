using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Liber.Domain.Catalog;
using Liber.Domain.Community;
using Liber.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Liber.IntegrationTests;

public class CollectionTests(LiberApiFactory api) : IClassFixture<LiberApiFactory>
{
    private const string Public = "/api/v1/collections";
    private const string Mine = "/api/v1/me/collections";

    private static string Unique(string text) => $"{text} {Guid.NewGuid().ToString("N")[..8]}";

    [Fact]
    public async Task Closed_collection_is_seen_only_by_its_owner_until_it_is_shared()
    {
        var (book, owner, other, guest) = (await api.AddPublishedBookAsync(), await api.RegisterAsync(), await api.RegisterAsync(), api.CreateClient());
        var title = Unique("Şəhər oxusu");
        var created = await CreateAsync(owner, title, bookId: book.Id);
        var url = $"{Public}/{created.Slug}";
        Assert.StartsWith("seher-oxusu-", created.Slug);

        var own = await owner.Client.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal((true, false, 1), (own.GetProperty("isMine").GetBoolean(), own.GetProperty("isPublic").GetBoolean(), own.GetProperty("books").GetArrayLength()));
        await HttpAssert.ProblemAsync(await other.Client.GetAsync(url), 404, "collection.not_found");
        await HttpAssert.ProblemAsync(await guest.GetAsync(url), 404, "collection.not_found");
        Assert.Equal(0, await CountAsync(guest, title));

        Assert.Equal(HttpStatusCode.NoContent, (await UpdateAsync(owner, created.Id, title, isPublic: true)).StatusCode);
        Assert.Equal(1, await CountAsync(guest, title));
        Assert.Equal(1, await CountAsync(guest, "seher oxusu"));
        var shared = await guest.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal((false, "Test Oxucu"), (shared.GetProperty("isMine").GetBoolean(), shared.GetProperty("owner").GetString()));
    }

    [Fact]
    public async Task Only_the_owner_changes_a_collection()
    {
        var (book, owner, other) = (await api.AddPublishedBookAsync(), await api.RegisterAsync(), await api.RegisterAsync());
        var (id, slug) = await CreateAsync(owner, Unique("Mənim"), isPublic: true, bookId: book.Id);

        await HttpAssert.ProblemAsync(await UpdateAsync(other, id, "Yad", isPublic: true), 404, "collection.not_found");
        await HttpAssert.ProblemAsync(await other.Client.PutAsync($"{Mine}/{id}/books/{book.Id}", null), 404, "collection.not_found");
        await HttpAssert.ProblemAsync(await other.Client.DeleteAsync($"{Mine}/{id}/books/{book.Id}"), 404, "collection.not_found");
        await HttpAssert.ProblemAsync(await ArrangeAsync(other, id, book), 404, "collection.not_found");
        await HttpAssert.ProblemAsync(await other.Client.DeleteAsync($"{Mine}/{id}"), 404, "collection.not_found");
        await HttpAssert.ProblemAsync(await api.CreateClient().DeleteAsync($"{Mine}/{id}"), 401, "auth.required");

        Assert.Equal(HttpStatusCode.NoContent, (await owner.Client.DeleteAsync($"{Mine}/{id}")).StatusCode);
        await HttpAssert.ProblemAsync(await owner.Client.GetAsync($"{Public}/{slug}"), 404, "collection.not_found");
        Assert.Equal(HttpStatusCode.OK, (await api.CreateClient().GetAsync($"/api/v1/books/{book.Slug}")).StatusCode);
    }

    [Fact]
    public async Task Books_are_added_ordered_and_removed()
    {
        var owner = await api.RegisterAsync();
        var (first, second, third) = (await api.AddPublishedBookAsync("Bir"), await api.AddPublishedBookAsync("İki"), await api.AddPublishedBookAsync("Üç"));
        var (id, slug) = await CreateAsync(owner, Unique("Sıra"), isPublic: true);
        foreach (var book in new[] { first, second, second, third })
            Assert.Equal(HttpStatusCode.NoContent, (await owner.Client.PutAsync($"{Mine}/{id}/books/{book.Id}", null)).StatusCode);
        Assert.Equal([first.Title, second.Title, third.Title], await TitlesAsync(owner, slug));

        await ArrangeAsync(owner, id, third, first, second);
        Assert.Equal([third.Title, first.Title, second.Title], await TitlesAsync(owner, slug));

        await HideAsync(first);
        Assert.Equal([third.Title, second.Title], await TitlesAsync(owner, slug));
        var item = (await SearchAsync(owner.Client, Mine)).GetProperty("items")[0];
        Assert.Equal((2, 2), (item.GetProperty("bookCount").GetInt32(), item.GetProperty("coverKeys").GetArrayLength()));

        await owner.Client.DeleteAsync($"{Mine}/{id}/books/{third.Id}");
        Assert.Equal([second.Title], await TitlesAsync(owner, slug));
        await HttpAssert.ProblemAsync(await owner.Client.PutAsync($"{Mine}/{id}/books/{Guid.NewGuid()}", null), 404, "book.not_found");
    }

    [Fact]
    public async Task Book_page_knows_which_collections_hold_the_book()
    {
        var (book, owner) = (await api.AddPublishedBookAsync(), await api.RegisterAsync());
        var (with, without) = (await CreateAsync(owner, "Olan", bookId: book.Id), await CreateAsync(owner, "Olmayan"));
        await CreateAsync(await api.RegisterAsync(), "Başqasının", bookId: book.Id);

        var choices = await owner.Client.GetFromJsonAsync<JsonElement>($"/api/v1/me/books/{book.Id}/collections");
        Assert.Equal(
            new Dictionary<Guid, bool> { [with.Id] = true, [without.Id] = false },
            choices.EnumerateArray().ToDictionary(c => c.GetProperty("id").GetGuid(), c => c.GetProperty("hasBook").GetBoolean()));
    }

    [Fact]
    public async Task Empty_shared_collection_is_not_offered_to_readers()
    {
        var owner = await api.RegisterAsync();
        var title = Unique("Boş");
        await CreateAsync(owner, title, isPublic: true);
        Assert.Equal(0, await CountAsync(api.CreateClient(), title));
        Assert.Equal(1, (await SearchAsync(owner.Client, Mine)).GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Wrong_input_and_limits_are_refused()
    {
        var (book, owner) = (await api.AddPublishedBookAsync(), await api.RegisterAsync());
        await HttpAssert.ProblemAsync(await owner.Client.PostAsJsonAsync(Mine, new { title = " " }), 400, "validation.failed");
        await HttpAssert.ProblemAsync(await owner.Client.PostAsJsonAsync(Mine, new { title = new string('a', 101) }), 400, "validation.failed");
        await HttpAssert.ProblemAsync(await owner.Client.PostAsJsonAsync(Mine, new { title = "Ad", bookId = Guid.NewGuid() }), 404, "book.not_found");

        var (id, slug) = await CreateAsync(owner, "Eyni ad");
        Assert.NotEqual(slug, (await CreateAsync(owner, "Eyni ad")).Slug);

        await WithDbAsync(async db =>
        {
            var others = await FillAsync(db, book);
            db.CollectionBooks.AddRange(others.Select((bookId, i) => new CollectionBook { CollectionId = id, BookId = bookId, SortOrder = i }));
            db.Collections.AddRange(Enumerable.Range(0, Collection.MaxPerReader - 2).Select(i => new Collection(owner.Id, Unique($"c{i}").Replace(' ', '-'), "Ad", null, false)));
            await db.SaveChangesAsync();
        });
        await HttpAssert.ProblemAsync(await owner.Client.PutAsync($"{Mine}/{id}/books/{book.Id}", null), 409, "collection.full");
        await HttpAssert.ProblemAsync(await owner.Client.PostAsJsonAsync(Mine, new { title = "Artıq" }), 409, "collection.too_many");
    }

    /// <summary>Adds enough bare books to fill one collection.</summary>
    private static async Task<List<Guid>> FillAsync(LiberDbContext db, Book like)
    {
        var books = Enumerable.Range(0, Collection.MaxBooks).Select(i => new Book(
            Unique($"b{i}").Replace(' ', '-'), new BookInfo("Dolu", "Təsvir", like.CategoryId, "az", null, []),
            new PdfFile("x.pdf", 1, TestBooks.NewHash(), 1), "x.webp", like.UploadedById, DateTime.UtcNow)).ToList();
        db.Books.AddRange(books);
        await db.SaveChangesAsync();
        return books.ConvertAll(b => b.Id);
    }

    private Task HideAsync(Book book) =>
        api.ChangeBookAsync(book.Id, b => typeof(Book).GetProperty(nameof(Book.IsHidden))!.SetValue(b, true));

    private async Task WithDbAsync(Func<LiberDbContext, Task> action)
    {
        await using var scope = api.Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<LiberDbContext>());
    }

    private static async Task<(Guid Id, string Slug)> CreateAsync(TestUser owner, string title, bool isPublic = false, Guid? bookId = null)
    {
        var response = await owner.Client.PostAsJsonAsync(Mine, new { title, isPublic, bookId });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (created.GetProperty("id").GetGuid(), created.GetProperty("slug").GetString()!);
    }

    private static Task<HttpResponseMessage> UpdateAsync(TestUser owner, Guid id, string title, bool isPublic) =>
        owner.Client.PutAsJsonAsync($"{Mine}/{id}", new { title, description = (string?)null, isPublic });

    private static Task<HttpResponseMessage> ArrangeAsync(TestUser owner, Guid id, params Book[] books) =>
        owner.Client.PutAsJsonAsync($"{Mine}/{id}/order", new { bookIds = books.Select(b => b.Id) });

    private static Task<JsonElement> SearchAsync(HttpClient client, string list, string search = "") =>
        client.GetFromJsonAsync<JsonElement>($"{list}?search={Uri.EscapeDataString(search)}");

    private static async Task<int> CountAsync(HttpClient client, string search) =>
        (await SearchAsync(client, Public, search)).GetProperty("totalCount").GetInt32();

    private static async Task<string[]> TitlesAsync(TestUser reader, string slug) =>
        [.. (await reader.Client.GetFromJsonAsync<JsonElement>($"{Public}/{slug}")).GetProperty("books").EnumerateArray().Select(b => b.GetProperty("title").GetString()!)];
}
