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
}

public interface IImageProcessor
{
    /// <summary>Returns a square WebP image without metadata, or null when the input is not a supported image.</summary>
    Stream? CreateSquareWebp(Stream source, int size);
}
