using Liber.Domain.Users;
using Liber.Infrastructure.Samples;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Liber.Infrastructure.Persistence;

public sealed class DatabaseInitializer(
    RoleManager<IdentityRole<Guid>> roles,
    UserManager<AppUser> users,
    IConfiguration configuration,
    TimeProvider clock,
    ILogger<DatabaseInitializer> logger)
{
    public static async Task RunAsync(IServiceProvider services, bool migrate, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var initializer = ActivatorUtilities.CreateInstance<DatabaseInitializer>(scope.ServiceProvider);
        if (migrate) await scope.ServiceProvider.GetRequiredService<LiberDbContext>().Database.MigrateAsync(ct);
        await initializer.SeedRolesAsync();
        await initializer.SeedAdminAsync();

        if (scope.ServiceProvider.GetRequiredService<IConfiguration>().GetValue<bool>("Seed:SampleData"))
            await ActivatorUtilities.CreateInstance<SampleCatalogSeeder>(scope.ServiceProvider).RunAsync(ct);
    }

    private async Task SeedRolesAsync()
    {
        foreach (var name in Roles.All)
            if (!await roles.RoleExistsAsync(name))
                Ensure(await roles.CreateAsync(new IdentityRole<Guid>(name) { Id = Guid.CreateVersion7() }));
    }

    private async Task SeedAdminAsync()
    {
        if ((await users.GetUsersInRoleAsync(Roles.Admin)).Count > 0) return;

        var email = configuration["Seed:AdminEmail"];
        var password = configuration["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("No admin exists. Set Seed:AdminEmail and Seed:AdminPassword in user-secrets");
            return;
        }

        var admin = new AppUser
        {
            UserName = email,
            Email = email,
            FullName = configuration["Seed:AdminName"] ?? "Liber Admin",
            CreatedUtc = clock.GetUtcNow().UtcDateTime
        };
        Ensure(await users.CreateAsync(admin, password));
        Ensure(await users.AddToRoleAsync(admin, Roles.Admin));
    }

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException($"Seeding failed: {string.Join(", ", result.Errors.Select(e => e.Code))}");
    }
}
