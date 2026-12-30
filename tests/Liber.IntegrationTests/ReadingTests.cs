using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Liber.Application.Common;
using Liber.Domain.Catalog;
using Liber.Domain.Community;
using Liber.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Liber.IntegrationTests;

public class ReadingTests(LiberApiFactory api) : IClassFixture<LiberApiFactory>
{
    private const string Me = "/api/v1/me";

    [Fact]
    public async Task Reading_stops_at_a_page_and_continues_from_it()
    {
        var (first, second, reader) = (await api.AddPublishedBookAsync("Bir"), await api.AddPublishedBookAsync("İki"), await api.RegisterAsync());
        Assert.Equal(JsonValueKind.Null, (await MineAsync(reader, first)).GetProperty("reading").ValueKind);

        var windows = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => SavePageAsync(reader, first, 1)));
        Assert.All(windows, answer => Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode));
        await SavePageAsync(reader, second, 1);
        await SavePageAsync(reader, first, 2);

        var place = (await MineAsync(reader, first)).GetProperty("reading");
        Assert.Equal(("Reading", 2), (place.GetProperty("shelf").GetString(), place.GetProperty("lastPage").GetInt32()));
        var list = await ListAsync(reader, "Reading");
        Assert.Equal([first.Title, second.Title], Titles(list));
        Assert.Equal((2, 2), (list[0].GetProperty("lastPage").GetInt32(), list[0].GetProperty("pageCount").GetInt32()));
        Assert.Empty(await ListAsync(await api.RegisterAsync(), "Reading"));
    }

    [Fact]
    public async Task Page_must_exist_in_a_public_book()
    {
        var (book, reader) = (await api.AddPublishedBookAsync(), await api.RegisterAsync());
        await HttpAssert.ProblemAsync(await SavePageAsync(await GuestAsync(), book, 1), 401, "auth.required");
        foreach (var page in new[] { 0, 3 })
        {
            await HttpAssert.ProblemAsync(await SavePageAsync(reader, book, page), 400, "book.page_invalid");
            await HttpAssert.ProblemAsync(await reader.Client.PutAsync($"{Me}/books/{book.Id}/bookmarks/{page}", null), 400, "book.page_invalid");
            await HttpAssert.ProblemAsync(await AddNoteAsync(reader, book, page, "Qeyd"), 400, "book.page_invalid");
        }

        await HideAsync(book);
        await HttpAssert.ProblemAsync(await SavePageAsync(reader, book, 1), 404, "book.not_found");
        await HttpAssert.ProblemAsync(await SetShelfAsync(reader, book, "WantToRead"), 404, "book.not_found");
        await HttpAssert.ProblemAsync(await AddNoteAsync(reader, book, 1, "Qeyd"), 404, "book.not_found");
    }

    [Fact]
    public async Task Book_is_on_one_list_at_a_time()
    {
        var (book, hidden, reader) = (await api.AddPublishedBookAsync("Dədə Qorqud"), await api.AddPublishedBookAsync(), await api.RegisterAsync());
        await SetShelfAsync(reader, hidden, "WantToRead");
        await HideAsync(hidden);
        await SetShelfAsync(reader, book, "WantToRead");
        Assert.Equal([book.Title], Titles(await ListAsync(reader, "WantToRead")));
        Assert.Equal([book.Title], Titles(await ListAsync(reader, "WantToRead", "&search=dede")));

        await SetShelfAsync(reader, book, "Finished");
        Assert.Empty(await ListAsync(reader, "WantToRead"));
        Assert.Equal([book.Title], Titles(await ListAsync(reader, "Finished")));

        for (var i = 0; i < 2; i++)
            Assert.Equal(HttpStatusCode.NoContent, (await reader.Client.DeleteAsync($"{Me}/books/{book.Id}/shelf")).StatusCode);
        Assert.Empty(await ListAsync(reader, "Finished"));

        await HttpAssert.ProblemAsync(await SetShelfAsync(reader, book, null), 400, "validation.failed");
        await HttpAssert.ProblemAsync(await reader.Client.PutAsJsonAsync($"{Me}/books/{book.Id}/shelf", new { shelf = 9 }), 400, "validation.failed");
        await HttpAssert.ProblemAsync(await reader.Client.GetAsync($"{Me}/reading?shelf=Lost"), 400, "request.invalid");
    }

    [Fact]
    public async Task Marks_are_seen_and_changed_only_by_their_reader()
    {
        var (book, reader, other) = (await api.AddPublishedBookAsync(), await api.RegisterAsync(), await api.RegisterAsync());
        foreach (var page in new[] { 2, 1, 2 })
            Assert.Equal(HttpStatusCode.NoContent, (await reader.Client.PutAsync($"{Me}/books/{book.Id}/bookmarks/{page}", null)).StatusCode);
        var note = await (await AddNoteAsync(reader, book, 2, "  Gözəl misra  ")).Content.ReadFromJsonAsync<JsonElement>();
        var url = $"{Me}/notes/{note.GetProperty("id").GetGuid()}";

        var marks = await MarksAsync(reader, book);
        Assert.Equal([1, 2], marks.GetProperty("bookmarks").EnumerateArray().Select(p => p.GetInt32()));
        Assert.Equal("Gözəl misra", Assert.Single(marks.GetProperty("notes").EnumerateArray()).GetProperty("text").GetString());

        Assert.Empty((await MarksAsync(other, book)).GetProperty("notes").EnumerateArray());
        await HttpAssert.ProblemAsync(await other.Client.PutAsJsonAsync(url, new { text = "Yad" }), 404, "note.not_found");
        await HttpAssert.ProblemAsync(await other.Client.DeleteAsync(url), 404, "note.not_found");

        await HttpAssert.ProblemAsync(await reader.Client.PutAsJsonAsync(url, new { text = " " }), 400, "validation.failed");
        var edited = await (await reader.Client.PutAsJsonAsync(url, new { text = "Dəyişdi" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Dəyişdi", edited.GetProperty("text").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await reader.Client.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await reader.Client.DeleteAsync($"{Me}/books/{book.Id}/bookmarks/1")).StatusCode);
        marks = await MarksAsync(reader, book);
        Assert.Equal([2], marks.GetProperty("bookmarks").EnumerateArray().Select(p => p.GetInt32()));
        Assert.Empty(marks.GetProperty("notes").EnumerateArray());
    }

    [Fact]
    public async Task One_book_holds_a_limited_number_of_notes()
    {
        var (book, reader) = (await api.AddPublishedBookAsync(), await api.RegisterAsync());
        await WithDbAsync(async db =>
        {
            db.BookNotes.AddRange(Enumerable.Range(0, BookNote.MaxPerBook).Select(i => new BookNote(reader.Id, book.Id, 1, $"{i}")));
            await db.SaveChangesAsync();
        });
        await HttpAssert.ProblemAsync(await AddNoteAsync(reader, book, 1, "Bir də"), 409, "note.too_many");
    }

    [Fact]
    public async Task Statistics_count_the_books_finished_in_the_year()
    {
        var (current, old, removed, reader) =
            (await api.AddPublishedBookAsync(), await api.AddPublishedBookAsync(), await api.AddPublishedBookAsync(), await api.RegisterAsync());
        var waiting = await api.AddPublishedBookAsync();
        foreach (var book in new[] { current, old, removed }) await SetShelfAsync(reader, book, "Finished");
        await SetShelfAsync(reader, waiting, "WantToRead");
        await HideAsync(removed);

        var year = TimeProvider.System.Today().Year;
        // The last second of the previous year by the clock in Baku.
        var lastYear = new DateOnly(year, 1, 1).StartUtc().AddSeconds(-1);
        await WithDbAsync(db => db.UserBooks.Where(u => u.UserId == reader.Id && u.BookId == old.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.ShelvedUtc, lastYear)));

        var now = await StatisticsAsync(reader);
        Assert.Equal((year, year - 1, 2, 4), (now.GetProperty("year").GetInt32(), now.GetProperty("firstYear").GetInt32(), Sum(now, "books"), Sum(now, "pages")));
        Assert.Equal((1, 0), (now.GetProperty("wantToRead").GetInt32(), now.GetProperty("reading").GetInt32()));
        Assert.Equal(2, now.GetProperty("categories").GetArrayLength());

        var before = await StatisticsAsync(reader, $"?year={year - 1}");
        Assert.Equal(1, before.GetProperty("months")[11].GetProperty("books").GetInt32());
        Assert.Equal(1, Sum(before, "books"));
        await HttpAssert.ProblemAsync(await reader.Client.GetAsync($"{Me}/reading/statistics?year=1"), 400, "validation.failed");
    }

    [Fact]
    public async Task Goal_is_set_changed_and_removed()
    {
        var reader = await api.RegisterAsync();
        Assert.Equal(JsonValueKind.Null, (await StatisticsAsync(reader)).GetProperty("targetBooks").ValueKind);
        await HttpAssert.ProblemAsync(await reader.Client.PutAsJsonAsync($"{Me}/reading/goal", new { targetBooks = 0 }), 400, "validation.failed");

        foreach (var target in new[] { 12, 20 })
        {
            Assert.Equal(HttpStatusCode.NoContent, (await reader.Client.PutAsJsonAsync($"{Me}/reading/goal", new { targetBooks = target })).StatusCode);
            Assert.Equal(target, (await StatisticsAsync(reader)).GetProperty("targetBooks").GetInt32());
        }

        await reader.Client.DeleteAsync($"{Me}/reading/goal");
        Assert.Equal(JsonValueKind.Null, (await StatisticsAsync(reader)).GetProperty("targetBooks").ValueKind);
    }

    private Task<TestUser> GuestAsync() => Task.FromResult(new TestUser(api.CreateClient(), "", Guid.Empty, "", ""));

    private Task HideAsync(Book book) =>
        api.ChangeBookAsync(book.Id, b => typeof(Book).GetProperty(nameof(Book.IsHidden))!.SetValue(b, true));

    private async Task WithDbAsync(Func<LiberDbContext, Task> action)
    {
        await using var scope = api.Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<LiberDbContext>());
    }

    private static Task<HttpResponseMessage> SavePageAsync(TestUser reader, Book book, int page) =>
        reader.Client.PutAsJsonAsync($"{Me}/books/{book.Id}/progress", new { page });

    private static Task<HttpResponseMessage> SetShelfAsync(TestUser reader, Book book, string? shelf) =>
        reader.Client.PutAsJsonAsync($"{Me}/books/{book.Id}/shelf", new { shelf });

    private static Task<HttpResponseMessage> AddNoteAsync(TestUser reader, Book book, int page, string text) =>
        reader.Client.PostAsJsonAsync($"{Me}/books/{book.Id}/notes", new { page, text });

    private static Task<JsonElement> MineAsync(TestUser reader, Book book) =>
        reader.Client.GetFromJsonAsync<JsonElement>($"{Me}/books/{book.Id}");

    private static Task<JsonElement> MarksAsync(TestUser reader, Book book) =>
        reader.Client.GetFromJsonAsync<JsonElement>($"{Me}/books/{book.Id}/marks");

    private static Task<JsonElement> StatisticsAsync(TestUser reader, string query = "") =>
        reader.Client.GetFromJsonAsync<JsonElement>($"{Me}/reading/statistics{query}");

    private static async Task<JsonElement[]> ListAsync(TestUser reader, string shelf, string query = "") =>
        [.. (await reader.Client.GetFromJsonAsync<JsonElement>($"{Me}/reading?shelf={shelf}{query}")).GetProperty("items").EnumerateArray()];

    private static string[] Titles(JsonElement[] items) => [.. items.Select(i => i.GetProperty("book").GetProperty("title").GetString()!)];

    private static int Sum(JsonElement statistics, string field) =>
        statistics.GetProperty("months").EnumerateArray().Sum(m => m.GetProperty(field).GetInt32());
}
