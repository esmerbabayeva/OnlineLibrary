using System.Text.RegularExpressions;
using Liber.Application.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Liber.Infrastructure.Files;

public sealed partial class LocalFileStorage(IConfiguration configuration, IHostEnvironment environment) : IFileStorage
{
    private readonly string _root = Path.GetFullPath(
        configuration["Storage:Root"] ?? Path.Combine("App_Data", "storage"), environment.ContentRootPath);

    public async Task<string> SaveAsync(string folder, string extension, Stream content, CancellationToken ct)
    {
        var key = $"{Guid.NewGuid():N}{extension}";
        Directory.CreateDirectory(Path.Combine(_root, folder));
        await using var file = new FileStream(GetPath(folder, key), FileMode.CreateNew, FileAccess.Write);
        await content.CopyToAsync(file, ct);
        return key;
    }

    public Stream? OpenRead(string folder, string key)
    {
        if (!KeyPattern().IsMatch(key)) return null;
        var path = GetPath(folder, key);
        return File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 4096, useAsync: true)
            : null;
    }

    public void Delete(string folder, string key)
    {
        if (KeyPattern().IsMatch(key)) File.Delete(GetPath(folder, key));
    }

    private string GetPath(string folder, string key) => Path.Combine(_root, folder, key);

    [GeneratedRegex(@"^[a-f0-9]{32}\.[a-z0-9]{2,5}\z")]
    private static partial Regex KeyPattern();
}
