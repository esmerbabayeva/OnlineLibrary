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
