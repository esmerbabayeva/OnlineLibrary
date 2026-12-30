using Liber.Domain.Catalog;
using Liber.Domain.Common;
using Liber.Domain.Community;
using Liber.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Liber.Infrastructure.Persistence;

public sealed class LiberDbContext(DbContextOptions<LiberDbContext> options, TimeProvider clock)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Author> Authors => Set<Author>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<BookStats> BookStats => Set<BookStats>();

    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<BookDownload> BookDownloads => Set<BookDownload>();
    public DbSet<Report> Reports => Set<Report>();

    public DbSet<UserBook> UserBooks => Set<UserBook>();
    public DbSet<Bookmark> Bookmarks => Set<Bookmark>();
    public DbSet<BookNote> BookNotes => Set<BookNote>();
    public DbSet<ReadingGoal> ReadingGoals => Set<ReadingGoal>();

    public DbSet<UserInterest> UserInterests => Set<UserInterest>();
    public DbSet<Collection> Collections => Set<Collection>();
    public DbSet<CollectionBook> CollectionBooks => Set<CollectionBook>();

    public DbSet<AuthorFollow> AuthorFollows => Set<AuthorFollow>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<BookRequest> BookRequests => Set<BookRequest>();

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State is EntityState.Added) entry.Entity.CreatedUtc = now;
            else if (entry.State is EntityState.Modified) entry.Entity.UpdatedUtc = now;
        }
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(LiberDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration) =>
        configuration.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();

    private sealed class UtcDateTimeConverter()
        : ValueConverter<DateTime, DateTime>(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
