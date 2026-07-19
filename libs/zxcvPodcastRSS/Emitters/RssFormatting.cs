using System.Globalization;

namespace zxcvPodcastRSS.Emitters;

public static class RssFormatting
{
    /// <summary>
    /// Formats duration milliseconds as H:MM:SS or MM:SS for itunes:duration.
    /// </summary>
    public static string FormatDuration(long durationMs)
    {
        if (durationMs < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(durationMs), "Duration cannot be negative.");
        }

        var totalSeconds = durationMs / 1000;
        var hours = totalSeconds / 3600;
        var minutes = (totalSeconds % 3600) / 60;
        var seconds = totalSeconds % 60;

        return hours > 0
            ? $"{hours}:{minutes:D2}:{seconds:D2}"
            : $"{minutes:D2}:{seconds:D2}";
    }

    /// <summary>
    /// Formats a timestamp as RFC 822 / RFC 1123 for RSS pubDate.
    /// </summary>
    public static string FormatPubDate(DateTimeOffset publishDate)
    {
        return publishDate.ToUniversalTime().ToString("r", CultureInfo.InvariantCulture);
    }

    public static string NormalizeExplicit(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "no";
        }

        return value.Trim().ToLowerInvariant() switch
        {
            "yes" or "true" => "yes",
            "clean" => "clean",
            _ => "no"
        };
    }
}
