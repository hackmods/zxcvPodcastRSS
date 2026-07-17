using FeedForge.Application.Abstractions;
using FeedForge.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FeedForge.Application.Uploads;

public interface ITusFileStore
{
    string GetFullPath(string key);

    Task EnsureEmptyFileAsync(string key, CancellationToken cancellationToken = default);
}

public sealed class TusUploadService
{
    private readonly IFeedForgeDbContext _db;
    private readonly ITusFileStore _files;

    public TusUploadService(IFeedForgeDbContext db, ITusFileStore files)
    {
        _db = db;
        _files = files;
    }

    public async Task<TusUpload> CreateAsync(
        long uploadLength,
        Guid? feedId,
        string? fileName,
        string? contentType,
        string? title,
        CancellationToken cancellationToken = default)
    {
        var id = Guid.NewGuid();
        var key = $"tus/{id:D}/{fileName ?? "upload.bin"}";
        await _files.EnsureEmptyFileAsync(key, cancellationToken);

        var upload = new TusUpload
        {
            Id = id,
            FeedId = feedId,
            StorageKey = key,
            UploadLength = uploadLength,
            UploadOffset = 0,
            FileName = fileName,
            ContentType = contentType,
            Title = title
        };
        _db.TusUploads.Add(upload);
        await _db.SaveChangesAsync(cancellationToken);
        return upload;
    }

    public Task<TusUpload?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.TusUploads.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public async Task<TusUpload> AppendAsync(Guid id, Stream body, long expectedOffset, CancellationToken cancellationToken = default)
    {
        var upload = await GetAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("Upload not found.");

        if (upload.IsComplete)
        {
            throw new InvalidOperationException("Upload already complete.");
        }

        if (expectedOffset != upload.UploadOffset)
        {
            throw new InvalidOperationException($"Conflict: expected offset {upload.UploadOffset}.");
        }

        var path = _files.GetFullPath(upload.StorageKey);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using (var fs = new FileStream(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read))
        {
            fs.Seek(upload.UploadOffset, SeekOrigin.Begin);
            await body.CopyToAsync(fs, cancellationToken);
            upload.UploadOffset = fs.Position;
        }

        if (upload.UploadOffset >= upload.UploadLength)
        {
            upload.IsComplete = true;
            upload.UploadOffset = upload.UploadLength;
        }

        upload.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);
        return upload;
    }
}
