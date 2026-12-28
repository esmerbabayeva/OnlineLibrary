using Liber.Application.Categories;
using Liber.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Liber.Infrastructure.Persistence;

internal sealed class CategoryRepository(LiberDbContext db) : ICategoryRepository
{
    public async Task<IReadOnlyList<CategoryDto>> ListAsync(CancellationToken ct) =>
        await db.Categories.AsNoTracking()
            .OrderBy(c => c.SortOrder).ThenBy(c => c.NameAz)
            .Select(c => new CategoryDto(
                c.Id, c.Slug, c.NameAz, c.NameEn, c.Icon, c.SortOrder,
                db.Books.Where(Book.IsPublic).Count(b => b.CategoryId == c.Id), c.RowVersion))
            .ToListAsync(ct);

    public Task<Category?> FindAsync(Guid id, CancellationToken ct) => db.Categories.SingleOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> ExistsAsync(Guid id, CancellationToken ct) => db.Categories.AnyAsync(c => c.Id == id, ct);

    public Task<bool> NameExistsAsync(string nameAz, string nameEn, Guid? exceptId, CancellationToken ct) =>
        db.Categories.AnyAsync(c => c.Id != exceptId && (c.NameAz == nameAz || c.NameEn == nameEn), ct);

    public Task<bool> HasBooksAsync(Guid id, CancellationToken ct) => db.Books.AnyAsync(b => b.CategoryId == id, ct);

    public async Task<IReadOnlyCollection<string>> SlugsStartingWithAsync(string slug, CancellationToken ct) =>
        await db.Categories.Where(c => c.Slug.StartsWith(slug)).Select(c => c.Slug).ToHashSetAsync(ct);

    public void Add(Category category) => db.Categories.Add(category);
}
