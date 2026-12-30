using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Liber.Domain.Catalog;

namespace Liber.IntegrationTests;

public class NotificationTests(LiberApiFactory api) : IClassFixture<LiberApiFactory>
{
    private const string Notifications = "/api/v1/me/notifications";
    private const string Follows = "/api/v1/me/authors";
    private const string Manage = "/api/v1/manage/books";

    [Fact]
    public async Task Uploader_hears_about_the_decision_on_the_site_and_by_email()
    {
        var (uploader, staff) = (await api.RegisterAsync(), await StaffAsync());
        await uploader.Client.PutAsJsonAsync("/api/v1/me/language", new { language = "en" });
        var (good, bad) = (await api.AddPendingBookAsync(uploader.Id), await api.AddPendingBookAsync(uploader.Id));

        await DecideAsync(staff, bad, "reject", "Səhifələr çatmır");
        var rejected = Assert.Single(await ListAsync(uploader));
        Assert.Equal(("BookRejected", bad.Title, "Səhifələr çatmır"), (Text(rejected, "type"), Text(rejected, "title"), Text(rejected, "reason")));
        Assert.Equal(bad.Id, rejected.GetProperty("bookId").GetGuid());
        Assert.Contains($"/my-uploads/{bad.Id}", api.Emails.LastTo(uploader.Email)!.HtmlBody);

        await DecideAsync(staff, good, "approve");
        var approved = (await ListAsync(uploader))[0];
        Assert.Equal(("BookApproved", good.Slug), (Text(approved, "type"), Text(approved, "bookSlug")));
        Assert.Contains("is now on Liber", api.Emails.LastTo(uploader.Email)!.Subject);
        Assert.Contains($"/books/{good.Slug}", api.Emails.LastTo(uploader.Email)!.HtmlBody);
        Assert.Equal(2, api.Emails.CountTo(uploader.Email));
    }

    [Fact]
    public async Task Refused_decision_is_not_announced()
    {
        var (uploader, staff) = (await api.RegisterAsync(), await StaffAsync());
        var book = await api.AddPendingBookAsync(uploader.Id);
        await DecideAsync(staff, book, "approve");
        var again = await staff.Client.PostAsJsonAsync($"{Manage}/{book.Id}/reject", new { reason = "x", rowVersion = await VersionAsync(staff, book) });
        await HttpAssert.ProblemAsync(again, 409, "book.not_pending");
        Assert.Single(await ListAsync(uploader));
        Assert.Equal(1, api.Emails.CountTo(uploader.Email));
    }

    [Fact]
    public async Task Followers_are_told_once_about_a_new_book()
    {
        var (uploader, follower, former, stranger, staff) =
            (await api.RegisterAsync(), await api.RegisterAsync(), await api.RegisterAsync(), await api.RegisterAsync(), await StaffAsync());
        var known = await api.AddPublishedBookAsync();
        var author = known.Authors.Single().AuthorId;
        foreach (var reader in new[] { uploader, follower, follower, former })
            Assert.Equal(HttpStatusCode.NoContent, (await reader.Client.PutAsync($"{Follows}/{author}/follow", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await former.Client.DeleteAsync($"{Follows}/{author}/follow")).StatusCode);

        var book = await api.AddPendingBookAsync(uploader.Id, author);
        Assert.Empty(await ListAsync(follower));
        await DecideAsync(staff, book, "approve");

        var news = Assert.Single(await ListAsync(follower));
        Assert.Equal(("NewBook", book.Slug), (Text(news, "type"), Text(news, "bookSlug")));
        Assert.StartsWith("Müəllif", Text(news, "authorName"));
        Assert.Equal(0, api.Emails.CountTo(follower.Email));
        Assert.Equal("BookApproved", Text(Assert.Single(await ListAsync(uploader)), "type"));
        Assert.Empty(await ListAsync(former));
        Assert.Empty(await ListAsync(stranger));
    }

    [Fact]
    public async Task Reader_sees_and_changes_only_own_follows()
    {
        var (reader, other) = (await api.RegisterAsync(), await api.RegisterAsync());
        var author = (await api.AddPublishedBookAsync()).Authors.Single().AuthorId;
        await HttpAssert.ProblemAsync(await api.CreateClient().PutAsync($"{Follows}/{author}/follow", null), 401, "auth.required");
        await HttpAssert.ProblemAsync(await reader.Client.PutAsync($"{Follows}/{Guid.NewGuid()}/follow", null), 404, "author.not_found");
        await reader.Client.PutAsync($"{Follows}/{author}/follow", null);

        Assert.True(await IsFollowingAsync(reader, author));
        Assert.False(await IsFollowingAsync(other, author));
        var followed = await reader.Client.GetFromJsonAsync<JsonElement>(Follows);
        Assert.Equal(author, Assert.Single(followed.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
        Assert.Equal(0, (await other.Client.GetFromJsonAsync<JsonElement>(Follows)).GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Notifications_are_marked_as_read_by_their_reader()
    {
        var (uploader, other, staff) = (await api.RegisterAsync(), await api.RegisterAsync(), await StaffAsync());
        for (var i = 0; i < 3; i++) await DecideAsync(staff, await api.AddPendingBookAsync(uploader.Id), "approve");
        await HttpAssert.ProblemAsync(await api.CreateClient().GetAsync(Notifications), 401, "auth.required");
        Assert.Equal(3, await UnreadAsync(uploader));

        var first = (await ListAsync(uploader))[0].GetProperty("id").GetGuid();
        await other.Client.PutAsync($"{Notifications}/{first}/read", null);
        await other.Client.PutAsync($"{Notifications}/read", null);
        Assert.Equal(3, await UnreadAsync(uploader));

        await uploader.Client.PutAsync($"{Notifications}/{first}/read", null);
        Assert.Equal(2, await UnreadAsync(uploader));
        Assert.Equal([true, false, false], (await ListAsync(uploader)).Select(n => n.GetProperty("isRead").GetBoolean()));
        await uploader.Client.PutAsync($"{Notifications}/read", null);
        Assert.Equal(0, await UnreadAsync(uploader));
    }

    private Task<TestUser> StaffAsync() => api.LoginAsync(LiberApiFactory.AdminEmail);

    private static string Text(JsonElement item, string name) => item.GetProperty(name).GetString()!;

    private static async Task<JsonElement[]> ListAsync(TestUser reader) =>
        (await reader.Client.GetFromJsonAsync<JsonElement>(Notifications)).GetProperty("items").EnumerateArray().ToArray();

    private static async Task<int> UnreadAsync(TestUser reader) =>
        (await reader.Client.GetFromJsonAsync<JsonElement>($"{Notifications}/unread-count")).GetProperty("count").GetInt32();

    private static async Task<bool> IsFollowingAsync(TestUser reader, Guid author) =>
        (await reader.Client.GetFromJsonAsync<JsonElement>($"{Follows}/{author}/follow")).GetProperty("isFollowing").GetBoolean();

    private static async Task<string> VersionAsync(TestUser staff, Book book) =>
        Text(await staff.Client.GetFromJsonAsync<JsonElement>($"{Manage}/{book.Id}"), "rowVersion");

    private static async Task DecideAsync(TestUser staff, Book book, string decision, string? reason = null)
    {
        var response = await staff.Client.PostAsJsonAsync($"{Manage}/{book.Id}/{decision}", new { reason, rowVersion = await VersionAsync(staff, book) });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
