using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Liber.Domain.Catalog;

namespace Liber.IntegrationTests;

public class RecommendationTests(LiberApiFactory api) : IClassFixture<LiberApiFactory>
{
    private const string Me = "/api/v1/me";

    [Fact]
    public async Task Similar_books_share_an_author_or_a_category_and_the_closest_come_first()
    {
        var book = await api.AddPublishedBookAsync("Əsas");
        var (category, author) = (book.CategoryId, AuthorOf(book));
        var sameCategory = await api.AddPublishedBookAsync("Kateqoriya", category, language: "en");
        var sameCategoryAndLanguage = await api.AddPublishedBookAsync("Kateqoriya və dil", category);
        var sameAuthor = await api.AddPublishedBookAsync("Müəllif", authorId: author, language: "en");
        var closest = await api.AddPublishedBookAsync("Hamısı", category, author);
        await HideAsync(await api.AddPublishedBookAsync("Gizli", category, author));
        await api.AddPublishedBookAsync("Yalnız dil");

        Assert.Equal([closest.Title, sameAuthor.Title, sameCategoryAndLanguage.Title, sameCategory.Title], Titles(await SimilarAsync(book)));

        for (var i = 0; i < 4; i++) await api.AddPublishedBookAsync($"Çox {i}", category);
        Assert.Equal(6, (await SimilarAsync(book)).GetArrayLength());

        await HideAsync(book);
        await HttpAssert.ProblemAsync(await api.CreateClient().GetAsync($"/api/v1/books/{book.Id}/similar"), 404, "book.not_found");
    }

    [Fact]
    public async Task Interests_are_replaced_as_a_whole()
    {
        var (first, second, reader) = (await api.AddPublishedBookAsync(), await api.AddPublishedBookAsync(), await api.RegisterAsync());
        await HttpAssert.ProblemAsync(await api.CreateClient().GetAsync($"{Me}/interests"), 401, "auth.required");
        Assert.Empty(await InterestsAsync(reader));

        await SetInterestsAsync(reader, first.CategoryId, first.CategoryId);
        Assert.Equal([first.CategoryId], await InterestsAsync(reader));
        await SetInterestsAsync(reader, first.CategoryId, second.CategoryId);
        Assert.Equal(2, (await InterestsAsync(reader)).Length);

        await HttpAssert.ProblemAsync(await PutInterestsAsync(reader, new { categoryIds = new[] { Guid.NewGuid() } }), 400, "book.category_invalid");
        await HttpAssert.ProblemAsync(await PutInterestsAsync(reader, new { }), 400, "validation.failed");
        Assert.Equal(2, (await InterestsAsync(reader)).Length);

        await SetInterestsAsync(reader);
        Assert.Empty(await InterestsAsync(reader));
    }

    [Fact]
    public async Task Interests_bring_books_the_reader_has_not_met()
    {
        var reader = await api.RegisterAsync();
        var fresh = await api.AddPublishedBookAsync("Yeni");
        var (favorite, opened, reviewed, downloaded) = (
            await api.AddPublishedBookAsync("Sevimli", fresh.CategoryId), await api.AddPublishedBookAsync("Açılmış", fresh.CategoryId),
            await api.AddPublishedBookAsync("Rəyli", fresh.CategoryId), await api.AddPublishedBookAsync("Endirilmiş", fresh.CategoryId));
        await api.AddPublishedBookAsync("Uzaq");
        Assert.Equal((false, 0), Summary(await RecommendedAsync(reader)));

        await SetInterestsAsync(reader, fresh.CategoryId);
        Assert.Equal((true, 5), Summary(await RecommendedAsync(reader)));

        await reader.Client.PutAsync($"{Me}/books/{favorite.Id}/favorite", null);
        await reader.Client.PutAsJsonAsync($"{Me}/books/{opened.Id}/progress", new { page = 1 });
        await ReviewAsync(reader, reviewed, 5);
        await reader.Client.GetAsync($"/api/v1/books/{downloaded.Id}/download");
        Assert.Equal([fresh.Title], Titles((await RecommendedAsync(reader)).GetProperty("books")));

        await HideAsync(fresh);
        Assert.Equal((true, 0), Summary(await RecommendedAsync(reader)));
    }

    [Fact]
    public async Task Liked_books_lead_to_their_authors_and_categories_and_disliked_ones_do_not()
    {
        var reader = await api.RegisterAsync();
        var (liked, disliked) = (await api.AddPublishedBookAsync(), await api.AddPublishedBookAsync());
        var sameCategory = await api.AddPublishedBookAsync("Kateqoriya", liked.CategoryId);
        var sameAuthor = await api.AddPublishedBookAsync("Müəllif", authorId: AuthorOf(liked));
        await api.AddPublishedBookAsync("Bəyənilməyən", disliked.CategoryId);

        await reader.Client.PutAsJsonAsync($"{Me}/books/{disliked.Id}/shelf", new { shelf = "Finished" });
        await ReviewAsync(reader, disliked, 1);
        Assert.Equal((false, 0), Summary(await RecommendedAsync(reader)));

        await ReviewAsync(reader, liked, 4);
        Assert.Equal([sameAuthor.Title, sameCategory.Title], Titles((await RecommendedAsync(reader)).GetProperty("books")));
    }

    private static Guid AuthorOf(Book book) => book.Authors.Single().AuthorId;

    private Task HideAsync(Book book) =>
        api.ChangeBookAsync(book.Id, b => typeof(Book).GetProperty(nameof(Book.IsHidden))!.SetValue(b, true));

    private Task<JsonElement> SimilarAsync(Book book) => api.CreateClient().GetFromJsonAsync<JsonElement>($"/api/v1/books/{book.Id}/similar");

    private static Task<JsonElement> RecommendedAsync(TestUser reader) => reader.Client.GetFromJsonAsync<JsonElement>($"{Me}/recommendations");

    private static async Task<Guid[]> InterestsAsync(TestUser reader) => (await reader.Client.GetFromJsonAsync<Guid[]>($"{Me}/interests"))!;

    private static Task<HttpResponseMessage> PutInterestsAsync(TestUser reader, object body) => reader.Client.PutAsJsonAsync($"{Me}/interests", body);

    private static async Task SetInterestsAsync(TestUser reader, params Guid[] categoryIds) =>
        Assert.Equal(HttpStatusCode.NoContent, (await PutInterestsAsync(reader, new { categoryIds })).StatusCode);

    private static async Task ReviewAsync(TestUser reader, Book book, int rating) =>
        Assert.Equal(HttpStatusCode.NoContent, (await reader.Client.PutAsJsonAsync($"{Me}/books/{book.Id}/review", new { rating })).StatusCode);

    private static string[] Titles(JsonElement books) => [.. books.EnumerateArray().Select(b => b.GetProperty("title").GetString()!)];

    private static (bool KnowsReader, int Books) Summary(JsonElement recommended) =>
        (recommended.GetProperty("knowsReader").GetBoolean(), recommended.GetProperty("books").GetArrayLength());
}
