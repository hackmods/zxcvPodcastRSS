namespace FeedForge.Application.Abstractions;

public interface IBlobStorage
{
    Task<StoredObject> PutAsync(Stream content, ObjectMetadata metadata, CancellationToken cancellationToken = default);

    Task<Stream> OpenReadAsync(string key, CancellationToken cancellationToken = default);

    Task<string> GetPublicUrlAsync(string key, TimeSpan? ttl = null);

    Task DeleteAsync(string key, CancellationToken cancellationToken = default);
}

public sealed record ObjectMetadata(
    string Key,
    string ContentType,
    long? ContentLength = null,
    IReadOnlyDictionary<string, string>? Tags = null);

public sealed record StoredObject(
    string Key,
    string PublicUrl,
    long ByteLength,
    string ContentType,
    string? Checksum);
