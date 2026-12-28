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

internal sealed class FavoriteConfiguration : IEntityTypeConfiguration<Favorite>
{
    public void Configure(EntityTypeBuilder<Favorite> builder)
    {
        builder.HasKey(f => new { f.UserId, f.BookId });
        builder.HasOne<AppUser>().WithMany().HasForeignKey(f => f.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Book>().WithMany().HasForeignKey(f => f.BookId).OnDelete(DeleteBehavior.Cascade);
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
