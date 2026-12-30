using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;

namespace Liber.IntegrationTests;

public class RateLimitTests(LiberApiFactory api) : IClassFixture<LiberApiFactory>
{
    private const string Me = "/api/v1/me";

    [Fact]
    public async Task Writing_is_limited_for_each_reader_apart()
    {
        await using var limited = api.WithWebHostBuilder(builder =>
        {
            foreach (var limit in new[] { "ReviewsPerMinute", "ReportsPerMinute", "RequestsPerMinute", "PasswordChangesPerQuarterHour" })
                builder.UseSetting($"RateLimits:{limit}", "2");
        });
        HttpClient ClientOf(TestUser user)
        {
            var client = limited.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user.AccessToken);
            return client;
        }

        var (book, reader, other) = (await api.AddPublishedBookAsync(), ClientOf(await api.RegisterAsync()), ClientOf(await api.RegisterAsync()));
        Func<HttpClient, Task<HttpResponseMessage>>[] actions =
        [
            client => client.PutAsJsonAsync($"{Me}/books/{book.Id}/review", new { rating = 5 }),
            client => client.PostAsJsonAsync($"/api/v1/books/{book.Id}/reports", new { type = "WrongInfo", description = "İl səhvdir" }),
            client => client.PostAsJsonAsync($"{Me}/requests", new { title = $"Kitab {Guid.NewGuid():N}" }),
            client => client.PutAsJsonAsync($"{Me}/password", new { currentPassword = "yanlis1", newPassword = "yenikitab99" })
        ];

        foreach (var action in actions)
        {
            for (var i = 0; i < 2; i++) Assert.NotEqual(HttpStatusCode.TooManyRequests, (await action(reader)).StatusCode);
            var refused = await action(reader);
            await HttpAssert.ProblemAsync(refused, 429, "request.too_many");
            Assert.True(refused.Headers.RetryAfter?.Delta > TimeSpan.Zero);
            Assert.NotEqual(HttpStatusCode.TooManyRequests, (await action(other)).StatusCode);
        }
    }

    [Fact]
    public async Task One_mailbox_gets_three_reset_emails_an_hour()
    {
        var (reader, other) = (await api.RegisterAsync(), await api.RegisterAsync());
        Task<HttpResponseMessage> AskAsync(string email) => api.CreateClient().PostAsJsonAsync("/api/v1/auth/forgot-password", new { email });

        for (var i = 0; i < 5; i++) Assert.Equal(HttpStatusCode.NoContent, (await AskAsync(reader.Email)).StatusCode);
        await AskAsync(other.Email);

        Assert.Equal(3, api.Emails.CountTo(reader.Email));
        Assert.Equal(1, api.Emails.CountTo(other.Email));
    }
}
