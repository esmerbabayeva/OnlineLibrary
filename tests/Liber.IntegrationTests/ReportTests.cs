using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Liber.Domain.Catalog;

namespace Liber.IntegrationTests;

public class ReportTests(LiberApiFactory api) : IClassFixture<LiberApiFactory>
{
    private const string Books = "/api/v1/books";
    private const string Manage = "/api/v1/manage";
    private const string Statistics = "/api/v1/admin/statistics";

    [Fact]
    public async Task Report_is_sent_once_and_closed_by_the_staff()
    {
        var (book, reader, staff) = (await api.AddPublishedBookAsync(), await api.RegisterAsync(), await StaffAsync());
        await HttpAssert.ProblemAsync(await api.CreateClient().PostAsJsonAsync($"{Books}/{book.Id}/reports", Broken), 401, "auth.required");
        var invalid = await HttpAssert.ProblemAsync(await SendAsync(reader, book, new { description = " " }), 400, "validation.failed");
        Assert.Equal("validation.required", invalid.GetProperty("errors").GetProperty("type")[0].GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(reader, book, Broken)).StatusCode);
        await HttpAssert.ProblemAsync(await SendAsync(reader, book, Broken), 409, "report.already_sent");
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(reader, book, new { type = "Copyright", description = "Hüquq mənimdir" })).StatusCode);

        await HttpAssert.ProblemAsync(await reader.Client.GetAsync($"{Manage}/reports"), 403, "auth.forbidden");
        var open = await FindAsync(staff, book, "&status=Open");
        Assert.Equal(["BrokenFile", "Copyright"], open.Select(r => r.GetProperty("type").GetString()!));

        var close = $"{Manage}/reports/{open[0].GetProperty("id").GetGuid()}/close";
        await HttpAssert.ProblemAsync(await staff.Client.PostAsJsonAsync(close, new { outcome = "Open" }), 400, "validation.failed");
        Assert.Equal(HttpStatusCode.NoContent, (await staff.Client.PostAsJsonAsync(close, new { outcome = "Dismissed", note = "Fayl açılır" })).StatusCode);
        await HttpAssert.ProblemAsync(await staff.Client.PostAsJsonAsync(close, new { outcome = "Resolved" }), 409, "report.already_closed");

        var closed = Assert.Single(await FindAsync(staff, book, "&status=Dismissed"));
        Assert.Equal("Fayl açılır", closed.GetProperty("note").GetString());
        Assert.False(string.IsNullOrEmpty(closed.GetProperty("closedBy").GetString()));
        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(reader, book, Broken)).StatusCode);
        Assert.Equal(["Copyright", "BrokenFile", "BrokenFile"], (await FindAsync(staff, book)).Select(r => r.GetProperty("type").GetString()!));
    }

    [Fact]
    public async Task Hidden_book_disappears_from_readers_and_can_return()
    {
        var (book, reader, staff) = (await api.AddPublishedBookAsync(), await api.RegisterAsync(), await StaffAsync());
        var hide = $"{Manage}/books/{book.Id}/hide";
        await HttpAssert.ProblemAsync(await reader.Client.PostAsJsonAsync(hide, new { reason = "x" }), 403, "auth.forbidden");
        await HttpAssert.ProblemAsync(await staff.Client.PostAsJsonAsync(hide, new { reason = "" }), 400, "validation.failed");
        Assert.Equal(HttpStatusCode.NoContent, (await staff.Client.PostAsJsonAsync(hide, new { reason = "Şikayət yoxlanılır" })).StatusCode);
        await HttpAssert.ProblemAsync(await staff.Client.PostAsJsonAsync(hide, new { reason = "Təkrar" }), 409, "book.not_published");

        await HttpAssert.ProblemAsync(await reader.Client.GetAsync($"{Books}/{book.Slug}"), 404, "book.not_found");
        await HttpAssert.ProblemAsync(await reader.Client.GetAsync($"{Books}/{book.Id}/download"), 404, "book.not_found");
        await HttpAssert.ProblemAsync(await SendAsync(reader, book, Broken), 404, "book.not_found");
        var listed = await staff.Client.GetFromJsonAsync<JsonElement>($"{Manage}/books?isHidden=true&search={Uri.EscapeDataString(book.Title)}");
        Assert.Equal(1, listed.GetProperty("totalCount").GetInt32());
        var opened = await staff.Client.GetFromJsonAsync<JsonElement>($"{Manage}/books/{book.Id}");
        Assert.Equal("Şikayət yoxlanılır", opened.GetProperty("hiddenReason").GetString());
        Assert.Equal("Hidden", opened.GetProperty("history")[0].GetProperty("action").GetString());

        Assert.Equal(HttpStatusCode.NoContent, (await staff.Client.PostAsync($"{Manage}/books/{book.Id}/unhide", null)).StatusCode);
        await HttpAssert.ProblemAsync(await staff.Client.PostAsync($"{Manage}/books/{book.Id}/unhide", null), 409, "book.not_hidden");
        Assert.Equal(HttpStatusCode.OK, (await reader.Client.GetAsync($"{Books}/{book.Slug}")).StatusCode);
    }

    [Fact]
    public async Task Statistics_count_what_readers_and_staff_did()
    {
        var (staff, reader) = (await StaffAsync(), await api.RegisterAsync());
        await HttpAssert.ProblemAsync(await reader.Client.GetAsync(Statistics), 403, "auth.forbidden");
        await HttpAssert.ProblemAsync(await reader.Client.GetAsync($"{Manage}/summary"), 403, "auth.forbidden");
        var before = await staff.Client.GetFromJsonAsync<JsonElement>(Statistics);

        var book = await api.AddPublishedBookAsync();
        await reader.Client.GetAsync($"{Books}/{book.Id}/download");
        await reader.Client.PutAsync($"/api/v1/me/books/{book.Id}/favorite", null);
        await reader.Client.PutAsJsonAsync($"/api/v1/me/books/{book.Id}/review", new { rating = 4 });
        await SendAsync(reader, book, Broken);
        var after = await staff.Client.GetFromJsonAsync<JsonElement>(Statistics);

        foreach (var name in new[] { "books", "downloads", "favorites", "reviews", "openReports", "authors" })
            Assert.Equal(1, Total(after, name) - Total(before, name));
        Assert.True(Total(after, "storageBytes") > Total(before, "storageBytes"));

        var months = after.GetProperty("months");
        Assert.Equal(12, months.GetArrayLength());
        Assert.Equal(1, months[11].GetProperty("downloads").GetInt32() - before.GetProperty("months")[11].GetProperty("downloads").GetInt32());
        Assert.True(months[11].GetProperty("newUsers").GetInt32() >= 2);
        Assert.Contains(after.GetProperty("popularBooks").EnumerateArray(), b => b.GetProperty("slug").GetString() == book.Slug);
        Assert.Contains(after.GetProperty("categories").EnumerateArray(), c => c.GetProperty("books").GetInt32() == 1 && c.GetProperty("downloads").GetInt32() == 1);

        var summary = await staff.Client.GetFromJsonAsync<JsonElement>($"{Manage}/summary");
        Assert.Equal(Total(after, "openReports"), summary.GetProperty("openReports").GetInt32());
    }

    private static readonly object Broken = new { type = "BrokenFile", description = "Fayl açılmır" };

    private Task<TestUser> StaffAsync() => api.LoginAsync(LiberApiFactory.AdminEmail);

    private static long Total(JsonElement statistics, string name) => statistics.GetProperty("totals").GetProperty(name).GetInt64();

    private static Task<HttpResponseMessage> SendAsync(TestUser reader, Book book, object report) =>
        reader.Client.PostAsJsonAsync($"{Books}/{book.Id}/reports", report);

    private static async Task<JsonElement[]> FindAsync(TestUser staff, Book book, string filter = "")
    {
        var page = await staff.Client.GetFromJsonAsync<JsonElement>($"{Manage}/reports?search={Uri.EscapeDataString(book.Title)}{filter}");
        return page.GetProperty("items").EnumerateArray().ToArray();
    }
}
