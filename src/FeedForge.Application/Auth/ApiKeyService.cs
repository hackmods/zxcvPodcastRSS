using System.Security.Cryptography;
using System.Text;
using FeedForge.Application.Abstractions;
using FeedForge.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FeedForge.Application.Auth;

public sealed class ApiKeyService
{
    private readonly IFeedForgeDbContext _db;

    public ApiKeyService(IFeedForgeDbContext db)
    {
        _db = db;
    }

    public async Task<(ApiKey Entity, string Plaintext)> CreateAsync(
        Guid workspaceId,
        string name,
        CancellationToken cancellationToken = default)
    {
        var random = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        var plaintext = $"ff_live_{random}";
        var prefix = plaintext[..16];
        var entity = new ApiKey
        {
            WorkspaceId = workspaceId,
            Name = name,
            Prefix = prefix,
            KeyHash = Hash(plaintext),
            IsActive = true
        };
        _db.ApiKeys.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (entity, plaintext);
    }

    public async Task<ApiKey?> ValidateAsync(string? bearerToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(bearerToken))
        {
            return null;
        }

        var token = bearerToken.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? bearerToken["Bearer ".Length..].Trim()
            : bearerToken.Trim();

        if (!token.StartsWith("ff_live_", StringComparison.Ordinal))
        {
            return null;
        }

        var hash = Hash(token);
        var key = await _db.ApiKeys.FirstOrDefaultAsync(
            k => k.KeyHash == hash && k.IsActive,
            cancellationToken);

        if (key is not null)
        {
            key.LastUsedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }

        return key;
    }

    public static string Hash(string plaintext)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(plaintext));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
