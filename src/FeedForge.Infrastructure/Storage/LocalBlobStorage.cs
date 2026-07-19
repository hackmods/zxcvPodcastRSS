using System.Security.Cryptography;
using FeedForge.Application.Abstractions;
using FeedForge.Application.Uploads;
using Microsoft.Extensions.Options;

namespace FeedForge.Infrastructure.Storage;

public sealed class LocalBlobStorageOptions
{
    public string RootPath { get; set; } = Path.Combine(Path.GetTempPath(), "feedforge-blobs");

    public string PublicBaseUrl { get; set; } = "http://localhost:8080/media";
}

public sealed class LocalBlobStorage : IBlobStorage, ITusFileStore
{
    private readonly LocalBlobStorageOptions _options;

    public LocalBlobStorage(IOptions<LocalBlobStorageOptions> options)
    {
        _options = options.Value;
        Directory.CreateDirectory(_options.RootPath);
    }

    public async Task<StoredObject> PutAsync(Stream content, ObjectMetadata metadata, CancellationToken cancellationToken = default)
    {
        var fullPath = GetFullPath(metadata.Key);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using (var file = File.Create(fullPath))
        {
            await content.CopyToAsync(file, cancellationToken);
            await file.FlushAsync(cancellationToken);
        }

        var length = new FileInfo(fullPath).Length;
        string checksum;
        await using (var read = File.OpenRead(fullPath))
        {
            var hash = await SHA256.HashDataAsync(read, cancellationToken);
            checksum = Convert.ToHexString(hash).ToLowerInvariant();
        }

        return new StoredObject(
            metadata.Key,
            await GetPublicUrlAsync(metadata.Key),
            length,
            metadata.ContentType,
            checksum);
    }

    public Task<Stream> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        var fullPath = GetFullPath(key);
        Stream stream = File.OpenRead(fullPath);
        return Task.FromResult(stream);
    }

    public Task<string> GetPublicUrlAsync(string key, TimeSpan? ttl = null)
    {
        var url = $"{_options.PublicBaseUrl.TrimEnd('/')}/{key.TrimStart('/')}";
        return Task.FromResult(url);
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        var fullPath = GetFullPath(key);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    public string GetFullPath(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Storage key is required.", nameof(key));
        }

        var root = Path.GetFullPath(_options.RootPath);
        var combined = Path.GetFullPath(Path.Combine(root, key.Replace('/', Path.DirectorySeparatorChar)));
        var rootPrefix = root.EndsWith(Path.DirectorySeparatorChar)
            ? root
            : root + Path.DirectorySeparatorChar;

        if (!combined.StartsWith(rootPrefix, StringComparison.Ordinal)
            && !string.Equals(combined, root, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Storage key escapes the configured blob root.");
        }

        return combined;
    }

    public Task EnsureEmptyFileAsync(string key, CancellationToken cancellationToken = default)
    {
        var fullPath = GetFullPath(key);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        if (!File.Exists(fullPath))
        {
            using var _ = File.Create(fullPath);
        }

        return Task.CompletedTask;
    }
}
