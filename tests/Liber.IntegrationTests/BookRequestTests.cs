using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Liber.Domain.Community;

namespace Liber.IntegrationTests;

public class BookRequestTests(LiberApiFactory api) : IClassFixture<LiberApiFactory>
{
    private const string Mine = "/api/v1/me/requests";
    private const string Open = "/api/v1/requests";
    private const string Manage = "/api/v1/manage/requests";

    [Fact]
    public async Task Reader_asks_once_and_can_withdraw_an_open_request()
    {
        var (reader, other) = (await api.RegisterAsync(), await api.RegisterAsync());
        var title = Unique("Əli və Nino");
        await HttpAssert.ProblemAsync(await api.CreateClient().PostAsJsonAsync(Mine, new { title }), 401, "auth.required");
        await HttpAssert.ProblemAsync(await reader.Client.PostAsJsonAsync(Mine, new { title = " " }), 400, "validation.failed");
        await AskAsync(reader, title, note: "Azərbaycan dilində olsa, yaxşı olar");
        await HttpAssert.ProblemAsync(
            await reader.Client.PostAsJsonAsync(Mine, new { title = title.ToUpperInvariant().Replace("ƏLİ", "Eli") }), 409, "request.already_sent");

        var shared = Assert.Single(await ListAsync(other, Open, title));
        Assert.Equal("Azərbaycan dilində olsa, yaxşı olar", shared.GetProperty("note").GetString());
        Assert.Equal(JsonValueKind.Null, shared.GetProperty("requester").ValueKind);

        var id = shared.GetProperty("id").GetGuid();
        await HttpAssert.ProblemAsync(await other.Client.DeleteAsync($"{Mine}/{id}"), 404, "request.not_found");
        Assert.Equal(HttpStatusCode.NoContent, (await reader.Client.DeleteAsync($"{Mine}/{id}")).StatusCode);
        Assert.Empty(await ListAsync(other, Open, title));
    }

    [Fact]
    public async Task Request_is_answered_with_a_published_book()
    {
        var (reader, staff) = (await api.RegisterAsync(), await StaffAsync());
        var title = Unique("Axtarılan kitab");
        await AskAsync(reader, title);
        await HttpAssert.ProblemAsync(await reader.Client.GetAsync(Manage), 403, "auth.forbidden");
        var request = Assert.Single(await ListAsync(staff, Manage, title));
        Assert.Equal("Test Oxucu", request.GetProperty("requester").GetString());
        var fulfill = $"{Manage}/{request.GetProperty("id").GetGuid()}/fulfill";

        var waiting = await api.AddPendingBookAsync(reader.Id);
        await HttpAssert.ProblemAsync(await reader.Client.PostAsJsonAsync(fulfill, new { bookId = waiting.Id }), 403, "auth.forbidden");
        await HttpAssert.ProblemAsync(await staff.Client.PostAsJsonAsync(fulfill, new { bookId = waiting.Id }), 404, "book.not_found");
        var book = await api.AddPublishedBookAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await staff.Client.PostAsJsonAsync(fulfill, new { bookId = book.Id })).StatusCode);
        await HttpAssert.ProblemAsync(await staff.Client.PostAsJsonAsync(fulfill, new { bookId = book.Id }), 409, "request.already_answered");

        var answered = Assert.Single(await ListAsync(reader, Mine, title));
        Assert.Equal("Fulfilled", answered.GetProperty("status").GetString());
        Assert.Equal(book.Slug, answered.GetProperty("book").GetProperty("slug").GetString());
        Assert.Empty(await ListAsync(reader, Open, title));
        await HttpAssert.ProblemAsync(await reader.Client.DeleteAsync($"{Mine}/{answered.GetProperty("id").GetGuid()}"), 404, "request.not_found");

        var notification = Assert.Single(await ListAsync(reader, "/api/v1/me/notifications"));
        Assert.Equal("RequestFulfilled", notification.GetProperty("type").GetString());
        Assert.Equal(book.Slug, notification.GetProperty("bookSlug").GetString());
        Assert.Contains($"/books/{book.Slug}", api.Emails.LastTo(reader.Email)!.HtmlBody);

        await api.ChangeBookAsync(book.Id, b => b.Hide(reader.Id, "Yoxlanılır", DateTime.UtcNow));
        Assert.Equal(JsonValueKind.Null, Assert.Single(await ListAsync(reader, Mine, title)).GetProperty("book").ValueKind);
    }

    [Fact]
    public async Task Request_is_declined_with_a_reason()
    {
        var (reader, staff) = (await api.RegisterAsync(), await StaffAsync());
        var title = Unique("Müəllif hüququ olan kitab");
        var before = await OpenCountAsync(staff);
        await AskAsync(reader, title);
        Assert.Equal(before + 1, await OpenCountAsync(staff));

        var decline = $"{Manage}/{Assert.Single(await ListAsync(staff, Manage, title)).GetProperty("id").GetGuid()}/decline";
        await HttpAssert.ProblemAsync(await staff.Client.PostAsJsonAsync(decline, new { reason = " " }), 400, "validation.failed");
        Assert.Equal(HttpStatusCode.NoContent, (await staff.Client.PostAsJsonAsync(decline, new { reason = "Hüquq sahibi icazə vermir" })).StatusCode);

        var declined = Assert.Single(await ListAsync(staff, $"{Manage}", title, "&status=Declined"));
        Assert.Equal("Hüquq sahibi icazə vermir", declined.GetProperty("reason").GetString());
        Assert.False(string.IsNullOrEmpty(declined.GetProperty("answeredBy").GetString()));
        Assert.Equal(before, await OpenCountAsync(staff));
        await AskAsync(reader, title);
    }

    [Fact]
    public async Task Open_requests_of_one_reader_are_limited()
    {
        var reader = await api.RegisterAsync();
        for (var i = 0; i < BookRequest.MaxOpenPerReader; i++) await AskAsync(reader, Unique("Kitab"));
        await HttpAssert.ProblemAsync(await reader.Client.PostAsJsonAsync(Mine, new { title = Unique("Kitab") }), 409, "request.limit_reached");
    }

    private static string Unique(string text) => $"{text} {Guid.NewGuid().ToString("N")[..8]}";

    private Task<TestUser> StaffAsync() => api.LoginAsync(LiberApiFactory.AdminEmail);

    private static async Task AskAsync(TestUser reader, string title, string? note = null) =>
        Assert.Equal(HttpStatusCode.NoContent, (await reader.Client.PostAsJsonAsync(Mine, new { title, note })).StatusCode);

    private static async Task<int> OpenCountAsync(TestUser staff) =>
        (await staff.Client.GetFromJsonAsync<JsonElement>("/api/v1/manage/summary")).GetProperty("openRequests").GetInt32();

    private static async Task<JsonElement[]> ListAsync(TestUser user, string path, string search = "", string filter = "") =>
        (await user.Client.GetFromJsonAsync<JsonElement>($"{path}?search={Uri.EscapeDataString(search)}{filter}")).GetProperty("items").EnumerateArray().ToArray();
}
