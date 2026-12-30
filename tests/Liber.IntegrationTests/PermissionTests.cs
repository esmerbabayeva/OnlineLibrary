using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Liber.IntegrationTests;

public class PermissionTests(LiberApiFactory api) : IClassFixture<LiberApiFactory>
{
    private const string Users = "/api/v1/admin/users";

    private Task<TestUser> AdminAsync() => api.LoginAsync(LiberApiFactory.AdminEmail);

    [Fact]
    public async Task User_management_is_closed_to_guests_and_users()
    {
        await HttpAssert.ProblemAsync(await api.CreateClient().GetAsync(Users), 401, "auth.required");
        var user = await api.RegisterAsync();
        await HttpAssert.ProblemAsync(await user.Client.GetAsync(Users), 403, "auth.forbidden");
    }

    [Fact]
    public async Task New_role_applies_at_once_and_a_manager_still_cannot_manage_users()
    {
        var admin = await AdminAsync();
        var user = await api.RegisterAsync();

        var response = await admin.Client.PutAsJsonAsync($"{Users}/{user.Id}/role", new { role = "Manager" });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await user.Client.GetAsync("/api/v1/me")).StatusCode);
        var manager = await api.LoginAsync(user.Email);
        Assert.Equal("Manager", manager.Role);
        await HttpAssert.ProblemAsync(await manager.Client.GetAsync(Users), 403, "auth.forbidden");
        await HttpAssert.ProblemAsync(await manager.Client.GetAsync("/api/v1/admin/statistics"), 403, "auth.forbidden");
        Assert.Equal(HttpStatusCode.OK, (await manager.Client.GetAsync("/api/v1/manage/summary")).StatusCode);
    }

    [Fact]
    public async Task Blocked_user_loses_access_until_unblocked()
    {
        var admin = await AdminAsync();
        var user = await api.RegisterAsync();
        Assert.Equal(HttpStatusCode.OK, (await user.Client.GetAsync("/api/v1/me")).StatusCode);

        await admin.Client.PutAsJsonAsync($"{Users}/{user.Id}/blocked", new { isBlocked = true });
        Assert.Equal(HttpStatusCode.Unauthorized, (await user.Client.GetAsync("/api/v1/me")).StatusCode);
        await HttpAssert.ProblemAsync(await user.Client.PostAsync("/api/v1/auth/refresh", null), 401, "auth.session_expired");
        var login = await api.CreateClient().PostAsJsonAsync("/api/v1/auth/login",
            new { email = user.Email, password = LiberApiFactory.Password });
        await HttpAssert.ProblemAsync(login, 403, "auth.account_blocked");

        await admin.Client.PutAsJsonAsync($"{Users}/{user.Id}/blocked", new { isBlocked = false });
        await api.LoginAsync(user.Email);
    }

    [Fact]
    public async Task Admin_cannot_demote_or_block_themselves()
    {
        var admin = await AdminAsync();
        await HttpAssert.ProblemAsync(
            await admin.Client.PutAsJsonAsync($"{Users}/{admin.Id}/role", new { role = "User" }), 409, "user.cannot_modify_self");
        await HttpAssert.ProblemAsync(
            await admin.Client.PutAsJsonAsync($"{Users}/{admin.Id}/blocked", new { isBlocked = true }), 409, "user.cannot_modify_self");
    }

    [Fact]
    public async Task Unknown_role_and_unknown_user_are_rejected()
    {
        var admin = await AdminAsync();
        await HttpAssert.ProblemAsync(
            await admin.Client.PutAsJsonAsync($"{Users}/{Guid.NewGuid()}/role", new { role = "Owner" }), 400, "validation.failed");
        await HttpAssert.ProblemAsync(
            await admin.Client.PutAsJsonAsync($"{Users}/{Guid.NewGuid()}/role", new { role = "User" }), 404, "user.not_found");
    }

    [Fact]
    public async Task User_list_filters_and_pages()
    {
        var admin = await AdminAsync();
        var marker = $"axtar{Guid.NewGuid():N}"[..15];
        for (var i = 0; i < 3; i++) await api.RegisterAsync($"{marker}{i}@example.com");

        var page = await admin.Client.GetFromJsonAsync<JsonElement>($"{Users}?search={marker}&role=User&page=2&pageSize=2&sort=Name");
        Assert.Equal(3, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, page.GetProperty("totalPages").GetInt32());
        Assert.Equal(1, page.GetProperty("items").GetArrayLength());

        var defaults = await admin.Client.GetFromJsonAsync<JsonElement>(Users);
        Assert.Equal(20, defaults.GetProperty("pageSize").GetInt32());
    }

    [Fact]
    public async Task Unknown_routes_use_the_common_error_format() =>
        await HttpAssert.ProblemAsync(await api.CreateClient().GetAsync("/api/v1/yoxdur"), 404, "resource.not_found");

    [Theory]
    [InlineData("/openapi/v1.json")]
    [InlineData("/scalar/")]
    public async Task Api_documentation_is_available_in_development(string path) =>
        Assert.Equal(HttpStatusCode.OK, (await api.CreateClient().GetAsync(path)).StatusCode);
}
