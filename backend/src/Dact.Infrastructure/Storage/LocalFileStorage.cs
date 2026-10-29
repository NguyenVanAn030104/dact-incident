using Dact.Application.Storage;

namespace Dact.Infrastructure.Storage;

public class LocalFileStorage : IFileStorage
{
    private readonly string _root;

    public LocalFileStorage(string root)
    {
        _root = root;
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Stream stream, string fileName, CancellationToken ct = default)
    {
        var ext = Path.GetExtension(fileName);
        var name = $"{Guid.NewGuid():N}{ext}";
        var full = Path.Combine(_root, name);
        await using var fs = File.Create(full);
        await stream.CopyToAsync(fs, ct);
        return name;
    }
}