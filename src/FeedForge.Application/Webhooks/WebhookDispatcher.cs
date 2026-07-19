using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FeedForge.Application.Abstractions;
using FeedForge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FeedForge.Application.Webhooks;

public sealed class WebhookDispatcher
{
    private readonly IFeedForgeDbContext _db;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<WebhookDispatcher> _logger;

    public WebhookDispatcher(
        IFeedForgeDbContext db,
        IHttpClientFactory httpClientFactory,
        ILogger<WebhookDispatcher> logger)
    {
        _db = db;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task DispatchAsync(
        Guid workspaceId,
        string eventName,
        object data,
        CancellationToken cancellationToken = default)
    {
        var endpoints = await _db.WebhookEndpoints
            .Where(w => w.WorkspaceId == workspaceId && w.IsActive)
            .ToListAsync(cancellationToken);

        if (endpoints.Count == 0)
        {
            return;
        }

        var envelope = new
        {
            id = Guid.NewGuid(),
            @event = eventName,
            createdAt = DateTimeOffset.UtcNow,
            data
        };
        var json = JsonSerializer.Serialize(envelope);
        var client = _httpClientFactory.CreateClient("webhooks");

        foreach (var endpoint in endpoints.Where(e => Matches(e.Events, eventName)))
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, endpoint.Url);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
                var signature = Sign(endpoint.Secret, json);
                request.Headers.TryAddWithoutValidation("X-FeedForge-Signature", $"sha256={signature}");
                request.Headers.TryAddWithoutValidation("X-FeedForge-Event", eventName);
                var response = await client.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Webhook {WebhookId} returned {Status} for {Event}",
                        endpoint.Id,
                        (int)response.StatusCode,
                        eventName);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Webhook {WebhookId} delivery failed", endpoint.Id);
            }
        }
    }

    public static string Sign(string secret, string payload)
    {
        var key = Encoding.UTF8.GetBytes(secret);
        var data = Encoding.UTF8.GetBytes(payload);
        var hash = HMACSHA256.HashData(key, data);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static bool ValidateSignature(string secret, string payload, string? header)
    {
        if (string.IsNullOrWhiteSpace(header))
        {
            return false;
        }

        var expected = Sign(secret, payload);
        var provided = header.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase)
            ? header["sha256=".Length..]
            : header;
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(provided.ToLowerInvariant()));
    }

    private static bool Matches(string events, string eventName)
        => events.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(e => string.Equals(e, eventName, StringComparison.OrdinalIgnoreCase)
                      || e == "*");
}
