using Liber.Application.Common;
using Liber.Domain.Catalog;
using Liber.Domain.Common;

namespace Liber.Application.Categories;

public interface ICategoryRepository
{
    Task<IReadOnlyList<CategoryDto>> ListAsync(CancellationToken ct);
    Task<Category?> FindAsync(Guid id, CancellationToken ct);
    Task<bool> ExistsAsync(Guid id, CancellationToken ct);
    Task<bool> NameExistsAsync(string nameAz, string nameEn, Guid? exceptId, CancellationToken ct);
    Task<bool> HasBooksAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyCollection<string>> SlugsStartingWithAsync(string slug, CancellationToken ct);
    void Add(Category category);
}

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> ListAsync(CancellationToken ct);
    Task<Result<Guid>> CreateAsync(SaveCategoryRequest request, CancellationToken ct);
    Task<Result> UpdateAsync(Guid id, SaveCategoryRequest request, CancellationToken ct);
    Task<Result> DeleteAsync(Guid id, CancellationToken ct);
}

public sealed class CategoryService(ICategoryRepository repository, IUnitOfWork unitOfWork) : ICategoryService
{
    public Task<IReadOnlyList<CategoryDto>> ListAsync(CancellationToken ct) => repository.ListAsync(ct);

    public async Task<Result<Guid>> CreateAsync(SaveCategoryRequest request, CancellationToken ct)
    {
        var (nameAz, nameEn) = (request.NameAz.Trim(), request.NameEn.Trim());
        if (await repository.NameExistsAsync(nameAz, nameEn, null, ct)) return Errors.Categories.NameTaken;

        var slug = Slug.Create(nameAz, "kateqoriya");
        var category = new Category
        {
            Slug = Slug.MakeUnique(slug, await repository.SlugsStartingWithAsync(slug, ct)),
            NameAz = nameAz,
            NameEn = nameEn,
            Icon = request.Icon,
            SortOrder = request.SortOrder
        };
        repository.Add(category);
        await unitOfWork.SaveChangesAsync(ct);
        return category.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, SaveCategoryRequest request, CancellationToken ct)
    {
        var category = await repository.FindAsync(id, ct);
        if (category is null) return Errors.Categories.NotFound;
        if (category.IsStale(request.RowVersion)) return Errors.Entities.Changed;

        var (nameAz, nameEn) = (request.NameAz.Trim(), request.NameEn.Trim());
        if (await repository.NameExistsAsync(nameAz, nameEn, id, ct)) return Errors.Categories.NameTaken;

        category.NameAz = nameAz;
        category.NameEn = nameEn;
        category.Icon = request.Icon;
        category.SortOrder = request.SortOrder;
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct)
    {
        var category = await repository.FindAsync(id, ct);
        if (category is null) return Errors.Categories.NotFound;
        if (await repository.HasBooksAsync(id, ct)) return Errors.Categories.HasBooks;

        category.Delete();
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
