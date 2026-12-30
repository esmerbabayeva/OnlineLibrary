using System.Globalization;
using Liber.Domain.Catalog;
using Liber.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Liber.Infrastructure.Persistence;

internal abstract class BaseEntityConfiguration<T> : IEntityTypeConfiguration<T> where T : BaseEntity
{
    protected const string NotDeleted = "[IsDeleted] = 0";

    public virtual void Configure(EntityTypeBuilder<T> builder)
    {
        builder.Property(e => e.RowVersion).IsRowVersion();
        builder.HasQueryFilter(e => !e.IsDeleted);
    }
}

internal sealed class CategoryConfiguration : BaseEntityConfiguration<Category>
{
    public override void Configure(EntityTypeBuilder<Category> builder)
    {
        base.Configure(builder);
        builder.Property(c => c.Slug).HasMaxLength(120).IsUnicode(false);
        builder.Property(c => c.NameAz).HasMaxLength(60);
        builder.Property(c => c.NameEn).HasMaxLength(60);
        builder.Property(c => c.Icon).HasMaxLength(40).IsUnicode(false);
        builder.HasIndex(c => c.Slug).IsUnique().HasFilter(NotDeleted);
        builder.HasIndex(c => c.NameAz).IsUnique().HasFilter(NotDeleted);
        builder.HasIndex(c => c.NameEn).IsUnique().HasFilter(NotDeleted);
    }
}

internal sealed class AuthorConfiguration : BaseEntityConfiguration<Author>
{
    public override void Configure(EntityTypeBuilder<Author> builder)
    {
        base.Configure(builder);
        builder.Property(a => a.Slug).HasMaxLength(120).IsUnicode(false);
        builder.Property(a => a.FullName).HasMaxLength(150);
        builder.Property(a => a.SearchName).HasMaxLength(300);
        builder.Property(a => a.BioAz).HasMaxLength(6000);
        builder.Property(a => a.BioEn).HasMaxLength(6000);
        builder.Property(a => a.PhotoKey).HasMaxLength(260);
        builder.Property(a => a.CountryCode).HasMaxLength(2).IsFixedLength().IsUnicode(false);
        builder.HasIndex(a => a.Slug).IsUnique().HasFilter(NotDeleted);
        builder.HasIndex(a => a.SearchName);
    }
}

internal sealed class BookConfiguration : BaseEntityConfiguration<Book>
{
    public override void Configure(EntityTypeBuilder<Book> builder)
    {
        base.Configure(builder);
        builder.Property(b => b.Slug).HasMaxLength(120).IsUnicode(false);
        builder.Property(b => b.Title).HasMaxLength(250);
        builder.Property(b => b.SearchTitle).HasMaxLength(500);
        builder.Property(b => b.Description).HasMaxLength(4000);
        builder.Property(b => b.LanguageCode).HasMaxLength(5).IsUnicode(false);
        builder.Property(b => b.CoverKey).HasMaxLength(260);
        builder.Property(b => b.PdfKey).HasMaxLength(260);
        builder.Property(b => b.PdfSha256).HasMaxLength(64).IsFixedLength().IsUnicode(false);
        builder.Property(b => b.RejectionReason).HasMaxLength(1000);
        builder.Property(b => b.HiddenReason).HasMaxLength(500);

        builder.HasOne(b => b.Category).WithMany().HasForeignKey(b => b.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(b => b.UploadedBy).WithMany().HasForeignKey(b => b.UploadedById).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(b => b.Stats).WithOne().HasForeignKey<BookStats>(s => s.BookId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(b => b.Stats).IsRequired();

        builder.HasIndex(b => b.Slug).IsUnique().HasFilter(NotDeleted);
        builder.HasIndex(b => b.PdfSha256).IsUnique().HasFilter($"{NotDeleted} AND [Status] <> {(byte)BookStatus.Rejected}");
        builder.HasIndex(b => new { b.Status, b.IsHidden, b.ApprovedUtc });
        builder.HasIndex(b => b.SearchTitle);
        builder.HasIndex(b => b.LanguageCode);
        builder.HasIndex(b => b.PublishedYear);
    }
}

internal sealed class BookStatsConfiguration : IEntityTypeConfiguration<BookStats>
{
    public void Configure(EntityTypeBuilder<BookStats> builder)
    {
        builder.ToTable("BookStats");
        builder.HasKey(s => s.BookId);
        builder.Property(s => s.RatingAverage).HasPrecision(3, 2).HasComputedColumnSql(
            "CONVERT(decimal(3,2), CASE WHEN [RatingCount] = 0 THEN 0 ELSE CONVERT(decimal(18,4), [RatingSum]) / [RatingCount] END)", stored: true);
        builder.Property(s => s.RatingScore).HasPrecision(6, 4).HasComputedColumnSql(string.Create(CultureInfo.InvariantCulture,
            $"CONVERT(decimal(6,4), ({BookStats.NeutralRatings * BookStats.NeutralRating} + [RatingSum]) / ({BookStats.NeutralRatings} + [RatingCount]))"), stored: true);
        builder.HasIndex(s => s.DownloadCount);
        builder.HasIndex(s => s.RatingScore);
    }
}

internal sealed class BookModerationLogConfiguration : IEntityTypeConfiguration<BookModerationLog>
{
    public void Configure(EntityTypeBuilder<BookModerationLog> builder)
    {
        builder.ToTable("BookModerationLogs");
        builder.Property(l => l.Reason).HasMaxLength(1000);
        builder.HasOne<Book>().WithMany(b => b.History).HasForeignKey(l => l.BookId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(l => l.Actor).WithMany().HasForeignKey(l => l.ActorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(l => new { l.BookId, l.CreatedUtc });
    }
}

internal sealed class BookAuthorConfiguration : IEntityTypeConfiguration<BookAuthor>
{
    public void Configure(EntityTypeBuilder<BookAuthor> builder)
    {
        builder.ToTable("BookAuthors");
        builder.HasKey(l => new { l.BookId, l.AuthorId });
        builder.HasOne(l => l.Book).WithMany(b => b.Authors).HasForeignKey(l => l.BookId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(l => l.Author).WithMany().HasForeignKey(l => l.AuthorId).OnDelete(DeleteBehavior.Restrict);
    }
}
