using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Liber.IntegrationTests;

public class AccountTests(LiberApiFactory api) : IClassFixture<LiberApiFactory>
{
    private const string Auth = "/api/v1/auth";
    private const string Me = "/api/v1/me";

    [Fact]
    public async Task Register_signs_in_as_an_ordinary_user()
    {
        var user = await api.RegisterAsync();
        var me = await user.Client.GetFromJsonAsync<JsonElement>(Me);

        Assert.Equal("User", user.Role);
        Assert.Equal(user.Email, me.GetProperty("email").GetString());
    }

    [Fact]
    public async Task Register_rejects_a_taken_email_regardless_of_case()
    {
        var user = await api.RegisterAsync();
        var response = await api.CreateClient().PostAsJsonAsync($"{Auth}/register",
            new { fullName = "Başqa", email = user.Email.ToUpperInvariant(), password = LiberApiFactory.Password });
        await HttpAssert.ProblemAsync(response, 409, "auth.email_taken");
    }

    [Fact]
    public async Task Invalid_fields_return_error_codes_per_field()
    {
        var response = await api.CreateClient().PostAsJsonAsync($"{Auth}/register", new { email = "yanlis", password = "1" });
        var problem = await HttpAssert.ProblemAsync(response, 400, "validation.failed");

        var errors = problem.GetProperty("errors");
        Assert.Equal("validation.required", errors.GetProperty("fullName")[0].GetString());
        Assert.Equal("validation.email", errors.GetProperty("email")[0].GetString());
        Assert.Equal("validation.password_weak", errors.GetProperty("password")[0].GetString());
    }

    [Fact]
    public async Task Malformed_json_is_a_client_error()
    {
        var response = await api.CreateClient().PostAsync($"{Auth}/login",
            new StringContent("{bad", Encoding.UTF8, "application/json"));
        await HttpAssert.ProblemAsync(response, 400, "request.invalid");
    }

    [Fact]
    public async Task Repeated_wrong_passwords_lock_the_account()
    {
        var user = await api.RegisterAsync();
        var client = api.CreateClient();
        for (var i = 0; i < 5; i++)
            await HttpAssert.ProblemAsync(await Login(client, user.Email, "yanlis123"), 401, "auth.invalid_credentials");

        await HttpAssert.ProblemAsync(await Login(client, user.Email, LiberApiFactory.Password), 403, "auth.locked_out");
    }

    [Fact]
    public async Task Refresh_works_from_the_cookie_until_logout()
    {
        var user = await api.RegisterAsync();

        var refreshed = await user.Client.PostAsync($"{Auth}/refresh", null);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        Assert.Contains("httponly", refreshed.Headers.GetValues("Set-Cookie").Single(), StringComparison.OrdinalIgnoreCase);

        Assert.Equal(HttpStatusCode.NoContent, (await user.Client.PostAsync($"{Auth}/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await user.Client.PostAsync($"{Auth}/refresh", null)).StatusCode);
    }

    [Fact]
    public async Task A_copied_cookie_stops_working_after_logout()
    {
        var client = api.CreateClient();
        var registered = await client.PostAsJsonAsync($"{Auth}/register",
            new { fullName = "Test", email = LiberApiFactory.NewEmail(), password = LiberApiFactory.Password });
        var cookie = registered.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        await client.PostAsync($"{Auth}/logout", null);

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Auth}/refresh") { Headers = { { "Cookie", cookie } } };
        await HttpAssert.ProblemAsync(await api.CreateClient().SendAsync(request), 401, "auth.session_expired");
    }

    [Fact]
    public async Task Password_reset_link_works_once_and_ends_open_sessions()
    {
        var user = await api.RegisterAsync();
        var anonymous = api.CreateClient();
        await anonymous.PostAsJsonAsync($"{Auth}/forgot-password", new { email = user.Email });
        var (userId, token) = api.Emails.LastResetLinkTo(user.Email);

        var body = new { userId, token, newPassword = "yenikitab99" };
        Assert.Equal(HttpStatusCode.NoContent, (await anonymous.PostAsJsonAsync($"{Auth}/reset-password", body)).StatusCode);
        await HttpAssert.ProblemAsync(await anonymous.PostAsJsonAsync($"{Auth}/reset-password", body), 400, "auth.reset_token_invalid");

        await HttpAssert.ProblemAsync(await user.Client.GetAsync(Me), 401, "auth.required");
        await HttpAssert.ProblemAsync(await user.Client.PostAsync($"{Auth}/refresh", null), 401, "auth.session_expired");
        await HttpAssert.ProblemAsync(await Login(anonymous, user.Email, LiberApiFactory.Password), 401, "auth.invalid_credentials");
        await api.LoginAsync(user.Email, "yenikitab99");
    }

    [Fact]
    public async Task Forgot_password_does_not_reveal_unknown_emails()
    {
        var email = LiberApiFactory.NewEmail();
        var response = await api.CreateClient().PostAsJsonAsync($"{Auth}/forgot-password", new { email });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(api.Emails.LastTo(email));
    }

    [Fact]
    public async Task Changing_the_password_keeps_this_device_and_signs_out_others()
    {
        var user = await api.RegisterAsync();
        var otherDevice = await api.LoginAsync(user.Email);

        await HttpAssert.ProblemAsync(await ChangePassword(user, "yanlis123"), 400, "auth.wrong_current_password");
        var changed = await TestUser.FromAsync(user.Client, user.Email, await ChangePassword(user, LiberApiFactory.Password));

        Assert.Equal(HttpStatusCode.OK, (await changed.Client.GetAsync(Me)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await changed.Client.PostAsync($"{Auth}/refresh", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await otherDevice.Client.GetAsync(Me)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await otherDevice.Client.PostAsync($"{Auth}/refresh", null)).StatusCode);
    }

    [Fact]
    public async Task Avatar_is_converted_served_and_removed()
    {
        var user = await api.RegisterAsync();
        var png = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

        var uploaded = await user.Client.PutAsync($"{Me}/avatar", File(png, "me.png"));
        uploaded.EnsureSuccessStatusCode();
        var key = (await uploaded.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("avatarKey").GetString();

        var image = await api.CreateClient().GetAsync($"/api/v1/avatars/{key}");
        Assert.Equal("image/webp", image.Content.Headers.ContentType?.MediaType);

        (await user.Client.DeleteAsync($"{Me}/avatar")).EnsureSuccessStatusCode();
        await HttpAssert.ProblemAsync(await api.CreateClient().GetAsync($"/api/v1/avatars/{key}"), 404, "file.not_found");
    }

    [Fact]
    public async Task Avatar_must_really_be_an_image()
    {
        var user = await api.RegisterAsync();
        var response = await user.Client.PutAsync($"{Me}/avatar", File("not an image"u8.ToArray(), "me.png"));
        await HttpAssert.ProblemAsync(response, 400, "file.image_invalid");
    }

    [Fact]
    public async Task Avatar_over_the_limit_is_rejected()
    {
        var user = await api.RegisterAsync();
        var response = await user.Client.PutAsync($"{Me}/avatar", File(new byte[5 * 1024 * 1024 + 1], "me.png"));
        await HttpAssert.ProblemAsync(response, 400, "file.image_too_large");
    }

    private static Task<HttpResponseMessage> Login(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync($"{Auth}/login", new { email, password });

    private static Task<HttpResponseMessage> ChangePassword(TestUser user, string current) =>
        user.Client.PutAsJsonAsync($"{Me}/password", new { currentPassword = current, newPassword = "yenikitab99" });

    private static MultipartFormDataContent File(byte[] bytes, string name)
    {
        var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return new MultipartFormDataContent { { content, "file", name } };
    }
}
