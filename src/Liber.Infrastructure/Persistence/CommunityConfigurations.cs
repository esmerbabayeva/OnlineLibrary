using Liber.Domain.Catalog;
using Liber.Domain.Community;
using Liber.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liber.Infrastructure.Persistence;

internal sealed class ReviewConfiguration : BaseEntityConfiguration<Review>
{
    public override void Configure(EntityTypeBuilder<Review> builder)
    {
        base.Configure(builder);
        builder.ToTable("Reviews", table => table.HasCheckConstraint("CK_Reviews_Rating", $"[Rating] BETWEEN {Review.MinRating} AND {Review.MaxRating}"));
        builder.Property(r => r.Text).HasMaxLength(2000);
        builder.HasOne(r => r.Book).WithMany().HasForeignKey(r => r.BookId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(r => r.User).WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => new { r.BookId, r.UserId }).IsUnique().HasFilter(NotDeleted);
        builder.HasIndex(r => r.CreatedUtc);
    }
}

internal sealed class ReportConfiguration : BaseEntityConfiguration<Report>
{
    public override void Configure(EntityTypeBuilder<Report> builder)
    {
        base.Configure(builder);
        builder.Property(r => r.Description).HasMaxLength(1000);
        builder.Property(r => r.Note).HasMaxLength(1000);
        builder.HasOne(r => r.Book).WithMany().HasForeignKey(r => r.BookId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(r => r.Reporter).WithMany().HasForeignKey(r => r.ReporterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.ClosedBy).WithMany().HasForeignKey(r => r.ClosedById).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => new { r.BookId, r.ReporterId, r.Type }).IsUnique()
            .HasFilter($"[Status] = {(byte)ReportStatus.Open} AND {NotDeleted}");
        builder.HasIndex(r => new { r.Status, r.CreatedUtc });
    }
}

internal sealed class FavoriteConfiguration : IEntityTypeConfiguration<Favorite>
{
    public void Configure(EntityTypeBuilder<Favorite> builder)
    {
        builder.HasKey(f => new { f.UserId, f.BookId });
        builder.HasOne<AppUser>().WithMany().HasForeignKey(f => f.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Book>().WithMany().HasForeignKey(f => f.BookId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CollectionConfiguration : BaseEntityConfiguration<Collection>
{
    public override void Configure(EntityTypeBuilder<Collection> builder)
    {
        base.Configure(builder);
        builder.Property(c => c.Slug).HasMaxLength(120).IsUnicode(false);
        builder.Property(c => c.Title).HasMaxLength(100);
        builder.Property(c => c.SearchTitle).HasMaxLength(200);
        builder.Property(c => c.Description).HasMaxLength(1000);
        builder.HasOne(c => c.Owner).WithMany().HasForeignKey(c => c.OwnerId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(c => c.Slug).IsUnique();
    }
}

internal sealed class CollectionBookConfiguration : IEntityTypeConfiguration<CollectionBook>
{
    public void Configure(EntityTypeBuilder<CollectionBook> builder)
    {
        builder.HasKey(l => new { l.CollectionId, l.BookId });
        builder.HasOne<Collection>().WithMany(c => c.Books).HasForeignKey(l => l.CollectionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(l => l.Book).WithMany().HasForeignKey(l => l.BookId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class UserInterestConfiguration : IEntityTypeConfiguration<UserInterest>
{
    public void Configure(EntityTypeBuilder<UserInterest> builder)
    {
        builder.HasKey(i => new { i.UserId, i.CategoryId });
        builder.HasOne<AppUser>().WithMany().HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Category>().WithMany().HasForeignKey(i => i.CategoryId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class AuthorFollowConfiguration : IEntityTypeConfiguration<AuthorFollow>
{
    public void Configure(EntityTypeBuilder<AuthorFollow> builder)
    {
        builder.HasKey(f => new { f.UserId, f.AuthorId });
        builder.HasOne<AppUser>().WithMany().HasForeignKey(f => f.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Author>().WithMany().HasForeignKey(f => f.AuthorId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.Property(n => n.Title).HasMaxLength(250);
        builder.Property(n => n.BookSlug).HasMaxLength(280).IsUnicode(false);
        builder.Property(n => n.AuthorName).HasMaxLength(150);
        builder.Property(n => n.Reason).HasMaxLength(1000);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(n => new { n.UserId, n.CreatedUtc });
        builder.HasIndex(n => n.UserId, "IX_Notifications_Unread").HasFilter("[ReadUtc] IS NULL");
    }
}

internal sealed class BookRequestConfiguration : BaseEntityConfiguration<BookRequest>
{
    public override void Configure(EntityTypeBuilder<BookRequest> builder)
    {
        base.Configure(builder);
        builder.Property(r => r.Title).HasMaxLength(250);
        builder.Property(r => r.AuthorName).HasMaxLength(150);
        builder.Property(r => r.Note).HasMaxLength(1000);
        builder.Property(r => r.SearchKey).HasMaxLength(500);
        builder.Property(r => r.Reason).HasMaxLength(1000);
        builder.HasOne(r => r.Requester).WithMany().HasForeignKey(r => r.RequesterId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(r => r.AnsweredBy).WithMany().HasForeignKey(r => r.AnsweredById).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Book>().WithMany().HasForeignKey(r => r.BookId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(r => new { r.Status, r.CreatedUtc });
    }
}

internal sealed class BookDownloadConfiguration : IEntityTypeConfiguration<BookDownload>
{
    public void Configure(EntityTypeBuilder<BookDownload> builder)
    {
        builder.HasKey(d => new { d.UserId, d.BookId });
        builder.HasOne<AppUser>().WithMany().HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Book>().WithMany().HasForeignKey(d => d.BookId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(d => d.FirstDownloadedUtc);
    }
}
