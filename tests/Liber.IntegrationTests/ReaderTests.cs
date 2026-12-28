using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Liber.Domain.Catalog;

namespace Liber.IntegrationTests;

public class ReaderTests(LiberApiFactory api) : IClassFixture<LiberApiFactory>
{
    private const string Me = "/api/v1/me";
    private const string Books = "/api/v1/books";
    private const string ManageReviews = "/api/v1/manage/reviews";

    [Fact]
    public async Task Download_counts_each_reader_once()
    {
        var (book, first, second) = (await api.AddPublishedBookAsync("Koroğlu: \"dastan\""), await api.RegisterAsync(), await api.RegisterAsync());
        var file = $"{Books}/{book.Id}/download";

        await HttpAssert.ProblemAsync(await api.CreateClient().GetAsync(file), 401, "auth.required");
        var answers = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => first.Client.GetAsync(file)));
        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.OK, answer.StatusCode));
        Assert.Equal("attachment", answers[0].Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal($"{book.Title}.pdf", answers[0].Content.Headers.ContentDisposition!.FileNameStar);
        await second.Client.GetAsync(file);
        await second.Client.GetAsync($"{Books}/{book.Id}/pdf");

        Assert.Equal(2, (await BookAsync(book)).GetProperty("downloadCount").GetInt32());
    }

    [Fact]
    public async Task Download_does_not_make_an_open_edit_form_outdated()
    {
        var (book, reader, staff) = (await api.AddPublishedBookAsync(), await api.RegisterAsync(), await StaffAsync());
        var opened = await staff.Client.GetFromJsonAsync<JsonElement>($"/api/v1/manage/books/{book.Id}");
        await reader.Client.GetAsync($"{Books}/{book.Id}/download");
        await RateAsync(reader, book, 5);

        var saved = await staff.Client.PutAsJsonAsync($"/api/v1/manage/books/{book.Id}", new
        {
            title = book.Title, description = "Yeni təsvir", categoryId = book.CategoryId, languageCode = "az",
            authorIds = opened.GetProperty("authors").EnumerateArray().Select(a => a.GetProperty("id").GetGuid()),
            rowVersion = opened.GetProperty("rowVersion").GetString()
        });
        Assert.Equal(HttpStatusCode.NoContent, saved.StatusCode);
    }

    [Fact]
    public async Task Favorites_belong_to_one_reader_and_skip_hidden_books()
    {
        var (first, second) = (await api.AddPublishedBookAsync("Birinci"), await api.AddPublishedBookAsync("İkinci"));
        var (reader, other) = (await api.RegisterAsync(), await api.RegisterAsync());
        await HttpAssert.ProblemAsync(await api.CreateClient().GetAsync($"{Me}/favorites"), 401, "auth.required");

        foreach (var book in new[] { first, second, second })
            Assert.Equal(HttpStatusCode.NoContent, (await reader.Client.PutAsync($"{Me}/books/{book.Id}/favorite", null)).StatusCode);
        Assert.Equal([second.Title, first.Title], await FavoritesAsync(reader));
        Assert.Equal([first.Title], await FavoritesAsync(reader, "?search=birinci"));
        Assert.Empty(await FavoritesAsync(other));
        Assert.True((await MineAsync(reader, first)).GetProperty("isFavorite").GetBoolean());

        await api.ChangeBookAsync(second.Id, book => typeof(Book).GetProperty(nameof(Book.IsHidden))!.SetValue(book, true));
        Assert.Equal([first.Title], await FavoritesAsync(reader));
        await HttpAssert.ProblemAsync(await other.Client.PutAsync($"{Me}/books/{second.Id}/favorite", null), 404, "book.not_found");

        await reader.Client.DeleteAsync($"{Me}/books/{first.Id}/favorite");
        Assert.Equal(HttpStatusCode.NoContent, (await reader.Client.DeleteAsync($"{Me}/books/{first.Id}/favorite")).StatusCode);
        Assert.Empty(await FavoritesAsync(reader));
    }

    [Fact]
    public async Task Rating_follows_every_change_of_the_reviews()
    {
        var (book, first, second) = (await api.AddPublishedBookAsync(), await api.RegisterAsync(), await api.RegisterAsync());
        await RateAsync(first, book, 5, "Çox bəyəndim");
        await RateAsync(second, book, 2);
        Assert.Equal((3.5m, 2), await RatingAsync(book));

        await RateAsync(second, book, 4, " ");
        Assert.Equal((4.5m, 2), await RatingAsync(book));

        var reviews = await api.CreateClient().GetFromJsonAsync<JsonElement>($"{Books}/{book.Id}/reviews");
        Assert.Equal("Çox bəyəndim", Assert.Single(reviews.GetProperty("items").EnumerateArray()).GetProperty("text").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await first.Client.DeleteAsync($"{Me}/books/{book.Id}/review")).StatusCode);
        Assert.Equal((4m, 1), await RatingAsync(book));
        await HttpAssert.ProblemAsync(await first.Client.DeleteAsync($"{Me}/books/{book.Id}/review"), 404, "review.not_found");

        await RateAsync(first, book, 1);
        Assert.Equal((2.5m, 2), await RatingAsync(book));
    }

    [Fact]
    public async Task Review_needs_an_account_a_rating_and_a_public_book()
    {
        var (book, reader) = (await api.AddPublishedBookAsync(), await api.RegisterAsync());
        var url = $"{Me}/books/{book.Id}/review";
        await HttpAssert.ProblemAsync(await api.CreateClient().PutAsJsonAsync(url, new { rating = 5 }), 401, "auth.required");
        var problem = await HttpAssert.ProblemAsync(await reader.Client.PutAsJsonAsync(url, new { rating = 6, text = new string('a', 2001) }), 400, "validation.failed");
        Assert.Equal("validation.rating_required", problem.GetProperty("errors").GetProperty("rating")[0].GetString());
        Assert.Equal("validation.too_long", problem.GetProperty("errors").GetProperty("text")[0].GetString());
        await HttpAssert.ProblemAsync(await reader.Client.PutAsJsonAsync($"{Me}/books/{Guid.NewGuid()}/review", new { rating = 5 }), 404, "book.not_found");
    }

    [Fact]
    public async Task Hidden_review_leaves_the_rating_and_is_closed_to_its_writer()
    {
        var (book, reader, staff) = (await api.AddPublishedBookAsync(), await api.RegisterAsync(), await StaffAsync());
        await RateAsync(reader, book, 1, "Təhqir");
        await HttpAssert.ProblemAsync(await reader.Client.GetAsync(ManageReviews), 403, "auth.forbidden");

        var found = await staff.Client.GetFromJsonAsync<JsonElement>($"{ManageReviews}?search={Uri.EscapeDataString(book.Title)}&rating=1");
        var id = Assert.Single(found.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid();
        await SetHiddenAsync(staff, id, true);
        await SetHiddenAsync(staff, id, true);

        Assert.Equal((0m, 0), await RatingAsync(book));
        Assert.True((await MineAsync(reader, book)).GetProperty("review").GetProperty("isHidden").GetBoolean());
        await HttpAssert.ProblemAsync(await reader.Client.PutAsJsonAsync($"{Me}/books/{book.Id}/review", new { rating = 5 }), 409, "review.hidden");
        await HttpAssert.ProblemAsync(await reader.Client.DeleteAsync($"{Me}/books/{book.Id}/review"), 409, "review.hidden");
        var visible = await api.CreateClient().GetFromJsonAsync<JsonElement>($"{Books}/{book.Id}/reviews");
        Assert.Equal(0, visible.GetProperty("totalCount").GetInt32());

        await SetHiddenAsync(staff, id, false);
        Assert.Equal((1m, 1), await RatingAsync(book));
    }

    private Task<TestUser> StaffAsync() => api.LoginAsync(LiberApiFactory.AdminEmail);

    private static async Task RateAsync(TestUser reader, Book book, int rating, string? text = null) => Assert.Equal(
        HttpStatusCode.NoContent, (await reader.Client.PutAsJsonAsync($"{Me}/books/{book.Id}/review", new { rating, text })).StatusCode);

    private static async Task SetHiddenAsync(TestUser staff, Guid id, bool isHidden) => Assert.Equal(
        HttpStatusCode.NoContent, (await staff.Client.PutAsJsonAsync($"{ManageReviews}/{id}/hidden", new { isHidden })).StatusCode);

    private static Task<JsonElement> MineAsync(TestUser reader, Book book) =>
        reader.Client.GetFromJsonAsync<JsonElement>($"{Me}/books/{book.Id}");

    private Task<JsonElement> BookAsync(Book book) => api.CreateClient().GetFromJsonAsync<JsonElement>($"{Books}/{book.Slug}");

    private async Task<(decimal Average, int Count)> RatingAsync(Book book)
    {
        var shown = await BookAsync(book);
        return (shown.GetProperty("ratingAverage").GetDecimal(), shown.GetProperty("ratingCount").GetInt32());
    }

    private static async Task<string[]> FavoritesAsync(TestUser reader, string query = "")
    {
        var page = await reader.Client.GetFromJsonAsync<JsonElement>($"{Me}/favorites{query}");
        return page.GetProperty("items").EnumerateArray().Select(b => b.GetProperty("title").GetString()!).ToArray();
    }
}
