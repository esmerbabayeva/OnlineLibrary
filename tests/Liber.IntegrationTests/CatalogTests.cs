using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Liber.Domain.Catalog;
using Liber.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Liber.IntegrationTests;

public class CatalogTests(LiberApiFactory api) : IClassFixture<LiberApiFactory>
{
    private const string Manage = "/api/v1/manage";
    private const string Books = "/api/v1/books";

    private static string Unique(string text) => $"{text} {Guid.NewGuid().ToString("N")[..8]}";

    private Task<TestUser> StaffAsync() => api.LoginAsync(LiberApiFactory.AdminEmail);

    [Theory]
    [InlineData("eli nino")]
    [InlineData("ƏLİ")]
    [InlineData("nino qurban")]
    public async Task Search_folds_letters_and_combines_title_with_author(string words)
    {
        var category = await AddCategoryAsync();
        var author = await AddAuthorAsync("Qurban Səid");
        await AddBookAsync("Əli və Nino", category.Id, [author]);
        await AddBookAsync("Başqa kitab", category.Id, [author]);

        var found = await SearchAsync($"search={Uri.EscapeDataString(words)}&category={category.Slug}");
        Assert.Equal(["Əli və Nino"], Titles(found));
    }

    [Fact]
    public async Task Filters_combine_and_results_are_paged()
    {
        var category = await AddCategoryAsync();
        var author = await AddAuthorAsync(Unique("Müəllif"));
        await AddBookAsync("A", category.Id, [author], "az", 1900);
        await AddBookAsync("B", category.Id, [author], "az", 1950);
        await AddBookAsync("C", category.Id, [author], "en", 1950);
        await AddBookAsync("D", category.Id, [author], "az", null);

        var filtered = await SearchAsync($"category={category.Slug}&language=az&yearFrom=1901&yearTo=1950");
        Assert.Equal(["B"], Titles(filtered));

        var page = await SearchAsync($"category={category.Slug}&sort=Title&page=2&pageSize=3");
        Assert.Equal(["D"], Titles(page));
        Assert.Equal(4, page.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Sorting_follows_date_downloads_and_rating()
    {
        var category = await AddCategoryAsync();
        var author = await AddAuthorAsync(Unique("Müəllif"));
        await AddBookAsync("Köhnə", category.Id, [author], downloads: 5, ratings: [5, 5, 5, 5], approvedDaysAgo: 3);
        await AddBookAsync("Orta", category.Id, [author], downloads: 9, approvedDaysAgo: 2);
        await AddBookAsync("Yeni", category.Id, [author], downloads: 1, ratings: [5], approvedDaysAgo: 1);

        Assert.Equal(["Yeni", "Orta", "Köhnə"], Titles(await SearchAsync($"category={category.Slug}")));
        Assert.Equal(["Orta", "Köhnə", "Yeni"], Titles(await SearchAsync($"category={category.Slug}&sort=Downloads")));
        Assert.Equal(["Köhnə", "Yeni", "Orta"], Titles(await SearchAsync($"category={category.Slug}&sort=Rating")));
    }

    [Fact]
    public async Task Books_waiting_for_approval_or_hidden_are_invisible_to_readers()
    {
        var category = await AddCategoryAsync();
        var author = await AddAuthorAsync(Unique("Müəllif"));
        var visible = await AddBookAsync(Unique("Görünən"), category.Id, [author]);
        var pending = await AddBookAsync(Unique("Gözləyən"), category.Id, [author], isApproved: false);
        var hidden = await AddBookAsync(Unique("Gizli"), category.Id, [author], isHidden: true);
        var client = api.CreateClient();

        Assert.Single(Titles(await SearchAsync($"category={category.Slug}")));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"{Books}/{visible.Slug}")).StatusCode);
        await HttpAssert.ProblemAsync(await client.GetAsync($"{Books}/{pending.Slug}"), 404, "book.not_found");
        await HttpAssert.ProblemAsync(await client.GetAsync($"{Books}/{hidden.Slug}"), 404, "book.not_found");

        var categories = await client.GetFromJsonAsync<JsonElement>("/api/v1/categories");
        var listed = categories.EnumerateArray().Single(c => c.GetProperty("slug").GetString() == category.Slug);
        Assert.Equal(1, listed.GetProperty("bookCount").GetInt32());

        var staff = await StaffAsync();
        var all = await staff.Client.GetFromJsonAsync<JsonElement>($"{Manage}/books?category={category.Slug}");
        Assert.Equal(3, all.GetProperty("totalCount").GetInt32());
        var waiting = await staff.Client.GetFromJsonAsync<JsonElement>($"{Manage}/books?category={category.Slug}&status=Pending");
        Assert.Equal(1, waiting.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData("pageSize=101")]
    [InlineData("page=0")]
    [InlineData("yearFrom=2000&yearTo=1990")]
    public async Task Invalid_list_queries_are_rejected(string query) =>
        await HttpAssert.ProblemAsync(await api.CreateClient().GetAsync($"{Books}?{query}"), 400, "validation.failed");

    [Theory]
    [InlineData("GET", "/books")]
    [InlineData("GET", "/authors")]
    [InlineData("POST", "/authors")]
    [InlineData("POST", "/categories")]
    [InlineData("DELETE", "/categories/7d5f3c3e-6f0b-4a53-9d5a-0f7f3a2b1c11")]
    public async Task Management_is_closed_to_guests_and_readers(string method, string path)
    {
        HttpRequestMessage Request() => new(new HttpMethod(method), Manage + path) { Content = JsonContent.Create(new { }) };
        await HttpAssert.ProblemAsync(await api.CreateClient().SendAsync(Request()), 401, "auth.required");
        var reader = await api.RegisterAsync();
        await HttpAssert.ProblemAsync(await reader.Client.SendAsync(Request()), 403, "auth.forbidden");
    }

    [Fact]
    public async Task Manager_edits_a_book_and_a_stale_form_is_refused()
    {
        var staff = await StaffAsync();
        var category = await AddCategoryAsync();
        var (first, second) = (await AddAuthorAsync(Unique("Bir")), await AddAuthorAsync(Unique("İki")));
        var book = await AddBookAsync("Köhnə ad", category.Id, [first]);
        var url = $"{Manage}/books/{book.Id}";
        var opened = await staff.Client.GetFromJsonAsync<JsonElement>(url);

        object Form(string title, params Guid[] authorIds) => new
        {
            title, description = "Təsvir", categoryId = category.Id, languageCode = "az", publishedYear = 1990, authorIds,
            rowVersion = opened.GetProperty("rowVersion").GetString()
        };

        Assert.Equal(HttpStatusCode.NoContent, (await staff.Client.PutAsJsonAsync(url, Form("Köhnə ad", second, first))).StatusCode);
        await HttpAssert.ProblemAsync(await staff.Client.PutAsJsonAsync(url, Form("Başqa ad", first)), 409, "entity.changed");

        var details = await api.CreateClient().GetFromJsonAsync<JsonElement>($"{Books}/{book.Slug}");
        Assert.Equal([second, first], details.GetProperty("authors").EnumerateArray().Select(a => a.GetProperty("id").GetGuid()));
    }

    [Fact]
    public async Task Book_form_errors_are_reported()
    {
        var staff = await StaffAsync();
        var category = await AddCategoryAsync();
        var author = await AddAuthorAsync(Unique("Müəllif"));
        var book = await AddBookAsync("Kitab", category.Id, [author]);
        var url = $"{Manage}/books/{book.Id}";
        var rowVersion = (await staff.Client.GetFromJsonAsync<JsonElement>(url)).GetProperty("rowVersion").GetString();

        var problem = await HttpAssert.ProblemAsync(await staff.Client.PutAsJsonAsync(url, new { publishedYear = 3000, rowVersion }), 400, "validation.failed");
        var errors = problem.GetProperty("errors");
        Assert.Equal("validation.required", errors.GetProperty("title")[0].GetString());
        Assert.Equal("validation.year", errors.GetProperty("publishedYear")[0].GetString());
        Assert.Equal("validation.author_required", errors.GetProperty("authorIds")[0].GetString());

        object Form(Guid categoryId, Guid authorId) => new
        {
            title = "Kitab", description = "Təsvir", categoryId, languageCode = "az", authorIds = new[] { authorId }, rowVersion
        };
        await HttpAssert.ProblemAsync(await staff.Client.PutAsJsonAsync(url, Form(Guid.NewGuid(), author)), 400, "book.category_invalid");
        await HttpAssert.ProblemAsync(await staff.Client.PutAsJsonAsync(url, Form(category.Id, Guid.NewGuid())), 400, "book.authors_invalid");
    }

    [Fact]
    public async Task Cover_is_replaced_and_a_missing_file_is_a_client_error()
    {
        var staff = await StaffAsync();
        var category = await AddCategoryAsync();
        var book = await AddBookAsync("Kitab", category.Id, [await AddAuthorAsync(Unique("Müəllif"))]);
        var url = $"{Manage}/books/{book.Id}/cover";

        Assert.Equal(HttpStatusCode.NoContent, (await staff.Client.PutAsync(url, Png())).StatusCode);
        var details = await api.CreateClient().GetFromJsonAsync<JsonElement>($"{Books}/{book.Slug}");
        var cover = await api.CreateClient().GetAsync($"/api/v1/covers/{details.GetProperty("coverKey").GetString()}");
        Assert.Equal("image/webp", cover.Content.Headers.ContentType?.MediaType);

        using var empty = new MultipartFormDataContent { { new StringContent("x"), "other" } };
        await HttpAssert.ProblemAsync(await staff.Client.PutAsync(url, empty), 400, "request.invalid");
    }

    [Fact]
    public async Task Categories_and_authors_with_books_cannot_be_deleted()
    {
        var staff = await StaffAsync();
        var category = await AddCategoryAsync();
        var author = await AddAuthorAsync(Unique("Müəllif"));
        var book = await AddBookAsync("Kitab", category.Id, [author], isApproved: false);

        await HttpAssert.ProblemAsync(await staff.Client.DeleteAsync($"{Manage}/categories/{category.Id}"), 409, "category.has_books");
        await HttpAssert.ProblemAsync(await staff.Client.DeleteAsync($"{Manage}/authors/{author}"), 409, "author.has_books");

        foreach (var path in new[] { $"books/{book.Id}", $"authors/{author}", $"categories/{category.Id}" })
            Assert.Equal(HttpStatusCode.NoContent, (await staff.Client.DeleteAsync($"{Manage}/{path}")).StatusCode);
        await HttpAssert.ProblemAsync(await staff.Client.GetAsync($"{Manage}/books/{book.Id}"), 404, "book.not_found");
    }

    [Fact]
    public async Task Category_names_are_unique_until_the_category_is_deleted()
    {
        var staff = await StaffAsync();
        var name = Unique("Şeir");
        object Form(string en) => new { nameAz = name, nameEn = en, icon = "feather", sortOrder = 1 };

        var created = await staff.Client.PostAsJsonAsync($"{Manage}/categories", Form(Unique("Poems")));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        await HttpAssert.ProblemAsync(await staff.Client.PostAsJsonAsync($"{Manage}/categories", Form(Unique("Verse"))), 409, "category.name_taken");

        var id = await created.Content.ReadFromJsonAsync<Guid>();
        await staff.Client.DeleteAsync($"{Manage}/categories/{id}");
        Assert.Equal(HttpStatusCode.Created, (await staff.Client.PostAsJsonAsync($"{Manage}/categories", Form(Unique("Verse")))).StatusCode);
    }

    [Fact]
    public async Task Author_is_created_with_partial_dates_photo_and_edited()
    {
        var staff = await StaffAsync();
        var name = Unique("Nizami Gəncəvi");
        var created = await staff.Client.PostAsJsonAsync($"{Manage}/authors",
            new { fullName = name, bioAz = "Şair", countryCode = "AZ", birthYear = 1141, deathYear = 1209 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = await created.Content.ReadFromJsonAsync<Guid>();

        Assert.Equal(HttpStatusCode.NoContent, (await staff.Client.PutAsync($"{Manage}/authors/{id}/photo", Png())).StatusCode);
        var author = await staff.Client.GetFromJsonAsync<JsonElement>($"{Manage}/authors/{id}");
        Assert.Equal(JsonValueKind.Null, author.GetProperty("birthMonth").ValueKind);
        Assert.NotNull(author.GetProperty("photoKey").GetString());

        var update = await staff.Client.PutAsJsonAsync($"{Manage}/authors/{id}",
            new { fullName = name, birthYear = 1141, rowVersion = author.GetProperty("rowVersion").GetString() });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var slug = author.GetProperty("slug").GetString();
        var shown = await api.CreateClient().GetFromJsonAsync<JsonElement>($"/api/v1/authors/{slug}");
        Assert.StartsWith("nizami-gencevi", slug);
        Assert.Equal(JsonValueKind.Null, shown.GetProperty("bioAz").ValueKind);
    }

    [Fact]
    public async Task Impossible_author_dates_are_rejected()
    {
        var staff = await StaffAsync();
        var response = await staff.Client.PostAsJsonAsync($"{Manage}/authors",
            new { fullName = "Test", birthYear = 1900, birthMonth = 2, birthDay = 30, deathYear = 1850 });
        var errors = (await HttpAssert.ProblemAsync(response, 400, "validation.failed")).GetProperty("errors");
        Assert.Equal("validation.date", errors.GetProperty("birthYear")[0].GetString());
        Assert.Equal("validation.death_before_birth", errors.GetProperty("deathYear")[0].GetString());
    }

    [Fact]
    public async Task Author_list_counts_only_public_books_for_readers()
    {
        var category = await AddCategoryAsync();
        var name = Unique("Sayılan");
        var author = await AddAuthorAsync(name);
        await AddBookAsync("Bir", category.Id, [author]);
        await AddBookAsync("İki", category.Id, [author], isApproved: false);

        var query = $"authors?search={Uri.EscapeDataString(name)}";
        var shown = await api.CreateClient().GetFromJsonAsync<JsonElement>($"/api/v1/{query}");
        var managed = await (await StaffAsync()).Client.GetFromJsonAsync<JsonElement>($"{Manage}/{query}");
        Assert.Equal(1, shown.GetProperty("items")[0].GetProperty("bookCount").GetInt32());
        Assert.Equal(2, managed.GetProperty("items")[0].GetProperty("bookCount").GetInt32());
    }

    private Task<JsonElement> SearchAsync(string query) => api.CreateClient().GetFromJsonAsync<JsonElement>($"{Books}?{query}");

    private static string[] Titles(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(b => b.GetProperty("title").GetString()!).ToArray();

    private static MultipartFormDataContent Png()
    {
        var content = new ByteArrayContent(Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="));
        content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return new MultipartFormDataContent { { content, "file", "a.png" } };
    }

    private Task<Category> AddCategoryAsync()
    {
        var name = Unique("Kateqoriya");
        return AddAsync(new Category { Slug = Domain.Common.Slug.Create(name, "x"), NameAz = name, NameEn = name, Icon = "book-open" });
    }

    private async Task<Guid> AddAuthorAsync(string name)
    {
        var unknown = new Domain.Common.PartialDate(null, null, null);
        var author = new Author(Domain.Common.Slug.Create(Unique(name), "x"), new AuthorInfo(name, null, null, null, unknown, unknown), true);
        return (await AddAsync(author)).Id;
    }

    private Task<Book> AddBookAsync(
        string title, Guid categoryId, Guid[] authors, string language = "az", int? year = 1950, bool isApproved = true,
        bool isHidden = false, int downloads = 0, int[]? ratings = null, int approvedDaysAgo = 0)
    {
        var info = new BookInfo(title, "Təsvir", categoryId, language, year, authors);
        return AddAsync(db =>
        {
            var book = new Book(Domain.Common.Slug.Create(Unique(title), "x"), info, new PdfFile("x.pdf", 10, new string('0', 64), 1),
                "x.webp", db.Users.Select(u => u.Id).First(), DateTime.UtcNow);
            if (isApproved) book.Approve(book.UploadedById, DateTime.UtcNow.AddDays(-approvedDaysAgo));
            var entry = db.Books.Add(book);
            entry.Property(b => b.IsHidden).CurrentValue = isHidden;
            var stats = db.Entry(book.Stats);
            stats.Property(s => s.DownloadCount).CurrentValue = downloads;
            stats.Property(s => s.RatingCount).CurrentValue = ratings?.Length ?? 0;
            stats.Property(s => s.RatingSum).CurrentValue = ratings?.Sum() ?? 0;
            return book;
        });
    }

    private Task<T> AddAsync<T>(T entity) where T : class => AddAsync(db => db.Set<T>().Add(entity).Entity);

    private async Task<T> AddAsync<T>(Func<LiberDbContext, T> add)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LiberDbContext>();
        var entity = add(db);
        await db.SaveChangesAsync();
        return entity;
    }
}
