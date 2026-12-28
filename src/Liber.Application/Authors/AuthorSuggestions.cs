using Liber.Application.Common;
using Liber.Domain.Catalog;
using Liber.Domain.Common;

namespace Liber.Application.Authors;

/// <summary>An author chosen from the catalogue by id, or the name of one that is not there yet.</summary>
public sealed record UploadAuthor(Guid? Id, string? Name);

public interface IAuthorSuggestions
{
    /// <summary>Returns author ids in the given order and adds unknown names as authors that wait for approval.</summary>
    Task<Result<IReadOnlyList<Guid>>> ResolveAsync(
        IReadOnlyList<UploadAuthor> chosen, IReadOnlyCollection<Guid> alreadyLinked, CancellationToken ct);

    Task ApproveAsync(IReadOnlyCollection<Guid> authorIds, CancellationToken ct);

    /// <summary>Deletes the given suggestions that no book uses any more.</summary>
    Task RemoveUnusedAsync(IReadOnlyCollection<Guid> authorIds, CancellationToken ct);
}

public sealed class AuthorSuggestions(IAuthorRepository repository, IUnitOfWork unitOfWork) : IAuthorSuggestions
{
    private static readonly PartialDate Unknown = new(null, null, null);

    public async Task<Result<IReadOnlyList<Guid>>> ResolveAsync(
        IReadOnlyList<UploadAuthor> chosen, IReadOnlyCollection<Guid> alreadyLinked, CancellationToken ct)
    {
        var known = chosen.Where(a => a.Id is not null).Select(a => a.Id!.Value).Distinct().ToList();
        if (!await repository.AllSelectableAsync(known, alreadyLinked, ct)) return Errors.Books.AuthorsInvalid;

        var ids = new List<Guid>();
        var addedSlugs = new HashSet<string>();
        foreach (var author in chosen)
        {
            var id = author.Id ?? await FindOrAddAsync(author.Name!.Trim(), addedSlugs, ct);
            if (!ids.Contains(id)) ids.Add(id);
        }
        return ids;
    }

    public async Task ApproveAsync(IReadOnlyCollection<Guid> authorIds, CancellationToken ct)
    {
        foreach (var author in await repository.FindSuggestionsAsync(authorIds, unusedOnly: false, ct)) author.Approve();
    }

    public async Task RemoveUnusedAsync(IReadOnlyCollection<Guid> authorIds, CancellationToken ct)
    {
        if (authorIds.Count == 0) return;
        foreach (var author in await repository.FindSuggestionsAsync(authorIds, unusedOnly: true, ct)) author.Delete();
        await unitOfWork.SaveChangesAsync(ct);
    }

    private async Task<Guid> FindOrAddAsync(string name, HashSet<string> addedSlugs, CancellationToken ct)
    {
        if (await repository.FindIdByNameAsync(SearchText.Fold(name), ct) is { } existing) return existing;

        var slug = Slug.Create(name, "muellif");
        var taken = (await repository.SlugsStartingWithAsync(slug, ct)).Concat(addedSlugs).ToHashSet();
        var author = new Author(
            Slug.MakeUnique(slug, taken), new AuthorInfo(name, null, null, null, Unknown, Unknown), isApproved: false);
        addedSlugs.Add(author.Slug);
        repository.Add(author);
        return author.Id;
    }
}
