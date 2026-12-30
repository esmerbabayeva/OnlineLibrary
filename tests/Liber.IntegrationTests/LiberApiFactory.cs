using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Liber.Application.Emails;
using Liber.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Liber.IntegrationTests;

/// <summary>Runs the real API against its own temporary SQL Server database, dropped afterwards.</summary>
public sealed class LiberApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@test.local";
    public const string Password = "kitab12345";

    private static readonly string SqlServer =
        Environment.GetEnvironmentVariable("LIBER_TEST_SQL") ?? "Server=localhost;Trusted_Connection=True;TrustServerCertificate=True";

    private readonly string _database = $"LiberTests_{Guid.NewGuid():N}";
    private readonly string _storage = Path.Combine(Path.GetTempPath(), $"liber-tests-{Guid.NewGuid():N}");

    public CapturingEmailQueue Emails { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", $"{SqlServer};Database={_database}");
        builder.UseSetting("Jwt:Key", new string('k', 48));
        builder.UseSetting("Seed:AdminEmail", AdminEmail);
        builder.UseSetting("Seed:AdminPassword", Password);
        builder.UseSetting("Seed:SampleData", "false");
        builder.UseSetting("Smtp:Host", "");
        builder.UseSetting("Storage:Root", _storage);
        foreach (var limit in new[] { "AuthPerMinute", "UploadsPerMinute", "ReviewsPerMinute", "ReportsPerMinute", "RequestsPerMinute", "PasswordChangesPerQuarterHour" })
            builder.UseSetting($"RateLimits:{limit}", "100000");
        builder.UseSetting("Serilog:MinimumLevel:Default", "Fatal");
        builder.ConfigureTestServices(services => services.AddSingleton<IEmailQueue>(Emails));
    }

    public Task InitializeAsync()
    {
        _ = Services;
        return Task.CompletedTask;
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await using (var scope = Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<LiberDbContext>().Database.EnsureDeletedAsync();
        if (Directory.Exists(_storage)) Directory.Delete(_storage, recursive: true);
        await base.DisposeAsync();
    }

    public bool HasStoredFile(string folder, string key) => File.Exists(Path.Combine(_storage, folder, key));

    public int CountStoredFiles(string folder) =>
        Directory.Exists(Path.Combine(_storage, folder)) ? Directory.GetFiles(Path.Combine(_storage, folder)).Length : 0;

    public static string NewEmail() => $"user-{Guid.NewGuid():N}@example.com";

    public async Task<TestUser> RegisterAsync(string? email = null)
    {
        email ??= NewEmail();
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new { fullName = "Test Oxucu", email, password = Password });
        return await TestUser.FromAsync(client, email, response);
    }

    public async Task<TestUser> LoginAsync(string email, string password = Password)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
        return await TestUser.FromAsync(client, email, response);
    }
}

public sealed record TestUser(HttpClient Client, string Email, Guid Id, string Role, string AccessToken)
{
    public static async Task<TestUser> FromAsync(HttpClient client, string email, HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("accessToken").GetString()!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var user = body.GetProperty("user");
        return new TestUser(client, email, user.GetProperty("id").GetGuid(), user.GetProperty("role").GetString()!, token);
    }
}

public sealed partial class CapturingEmailQueue : IEmailQueue
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public ValueTask EnqueueAsync(EmailMessage message, CancellationToken ct)
    {
        _sent.Enqueue(message);
        return ValueTask.CompletedTask;
    }

    public int CountTo(string email) => _sent.Count(m => m.To == email);

    public EmailMessage? LastTo(string email) => _sent.LastOrDefault(m => m.To == email);

    public (Guid User, string Token) LastResetLinkTo(string email)
    {
        var match = ResetLink().Match(System.Net.WebUtility.HtmlDecode(LastTo(email)!.HtmlBody));
        return (Guid.Parse(match.Groups[1].Value), match.Groups[2].Value);
    }

    [GeneratedRegex(@"user=([0-9a-f-]+)&token=([\w-]+)")]
    private static partial Regex ResetLink();
}

public static class HttpAssert
{
    public static async Task<JsonElement> ProblemAsync(HttpResponseMessage response, int status, string code)
    {
        Assert.Equal(status, (int)response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(code, problem.GetProperty("errorCode").GetString());
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("traceId").GetString()));
        return problem;
    }
}
