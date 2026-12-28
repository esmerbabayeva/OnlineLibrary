namespace Liber.Application.Common;

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct);

    /// <summary>Commits when the operation succeeds, rolls back when it returns an error or throws.</summary>
    Task<TResult> InTransactionAsync<TResult>(Func<Task<TResult>> operation, CancellationToken ct) where TResult : Result;
}

public interface IFileStorage
{
    Task<string> SaveAsync(string folder, string extension, Stream content, CancellationToken ct);
    Stream? OpenRead(string folder, string key);
    void Delete(string folder, string key);
}

public static class StorageFolders
{
    public const string Avatars = "avatars";
    public const string Covers = "covers";
    public const string AuthorPhotos = "author-photos";
    public const string Books = "books";
}

public enum ImageFit
{
    /// <summary>Fills the whole frame and crops the edges.</summary>
    Cover,

    /// <summary>Keeps the whole image and never enlarges it.</summary>
    Contain
}

public interface IImageProcessor
{
    /// <summary>Returns a WebP image without metadata, or null when the input is not a supported image.</summary>
    Stream? CreateWebp(Stream source, int width, int height, ImageFit fit);
}
