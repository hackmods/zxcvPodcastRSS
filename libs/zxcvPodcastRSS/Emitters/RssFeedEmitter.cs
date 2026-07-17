using System.Text;
using System.Xml;
using zxcvPodcastRSS.Snapshots;

namespace zxcvPodcastRSS.Emitters;

/// <summary>
/// RSS 2.0 + iTunes + Podcast Index emitter using XmlWriter.
/// </summary>
public sealed class RssFeedEmitter : IFeedEmitter
{
    public const string ItunesNamespace = "http://www.itunes.com/dtds/podcast-1.0.dtd";
    public const string AtomNamespace = "http://www.w3.org/2005/Atom";
    public const string PodcastNamespace = "https://podcastindex.org/namespace/1.0";

    public string FormatId => "rss-itunes";

    public string ContentType => "application/rss+xml; charset=utf-8";

    public string Render(FeedSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(snapshot.Channel);

        var settings = new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            Indent = true,
            OmitXmlDeclaration = false,
            NewLineChars = "\n",
            NewLineHandling = NewLineHandling.Replace
        };

        // StringWriter reports UTF-16 by default; override so the XML declaration is utf-8.
        using var stringWriter = new Utf8StringWriter();
        using (var writer = XmlWriter.Create(stringWriter, settings))
        {
            writer.WriteStartDocument();
            writer.WriteStartElement("rss");
            writer.WriteAttributeString("version", "2.0");
            writer.WriteAttributeString("xmlns", "itunes", null, ItunesNamespace);
            writer.WriteAttributeString("xmlns", "atom", null, AtomNamespace);
            writer.WriteAttributeString("xmlns", "podcast", null, PodcastNamespace);

            writer.WriteStartElement("channel");
            WriteChannel(writer, snapshot.Channel);

            foreach (var episode in snapshot.Episodes)
            {
                WriteEpisode(writer, episode);
            }

            writer.WriteEndElement(); // channel
            writer.WriteEndElement(); // rss
            writer.WriteEndDocument();
        }

        return stringWriter.ToString();
    }

    private sealed class Utf8StringWriter : StringWriter
    {
        public override Encoding Encoding => new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
    }

    private static void WriteChannel(XmlWriter writer, FeedChannelSnapshot channel)
    {
        WriteElement(writer, "title", channel.Title);
        WriteElement(writer, "link", channel.Link);
        WriteElement(writer, "language", string.IsNullOrWhiteSpace(channel.Language) ? "en-us" : channel.Language);
        WriteOptionalItunes(writer, "subtitle", channel.Subtitle);
        WriteOptionalItunes(writer, "author", channel.Author);
        WriteOptionalItunes(writer, "summary", channel.Summary);
        WriteElement(writer, "description", channel.Description ?? channel.Summary ?? string.Empty);

        if (!string.IsNullOrWhiteSpace(channel.OwnerName) || !string.IsNullOrWhiteSpace(channel.OwnerEmail))
        {
            writer.WriteStartElement("itunes", "owner", ItunesNamespace);
            WriteOptionalItunes(writer, "name", channel.OwnerName);
            WriteOptionalItunes(writer, "email", channel.OwnerEmail);
            writer.WriteEndElement();
        }

        WriteItunes(writer, "explicit", RssFormatting.NormalizeExplicit(channel.Explicit));

        if (!string.IsNullOrWhiteSpace(channel.ImageUrl))
        {
            writer.WriteStartElement("itunes", "image", ItunesNamespace);
            writer.WriteAttributeString("href", channel.ImageUrl);
            writer.WriteEndElement();
        }

        if (!string.IsNullOrWhiteSpace(channel.Category))
        {
            writer.WriteStartElement("itunes", "category", ItunesNamespace);
            writer.WriteAttributeString("text", channel.Category);
            writer.WriteEndElement();
        }

        if (!string.IsNullOrWhiteSpace(channel.SelfLink))
        {
            writer.WriteStartElement("atom", "link", AtomNamespace);
            writer.WriteAttributeString("href", channel.SelfLink);
            writer.WriteAttributeString("rel", "self");
            writer.WriteAttributeString("type", "application/rss+xml");
            writer.WriteEndElement();
        }
    }

    private static void WriteEpisode(XmlWriter writer, EpisodeSnapshot episode)
    {
        if (string.IsNullOrWhiteSpace(episode.Guid))
        {
            throw new InvalidOperationException("Episode GUID is required and must be stable.");
        }

        if (string.IsNullOrWhiteSpace(episode.EnclosureUrl))
        {
            throw new InvalidOperationException($"Episode '{episode.Title}' is missing EnclosureUrl.");
        }

        if (episode.ByteLength <= 0)
        {
            throw new InvalidOperationException($"Episode '{episode.Title}' must have ByteLength > 0.");
        }

        if (string.IsNullOrWhiteSpace(episode.MimeType))
        {
            throw new InvalidOperationException($"Episode '{episode.Title}' must have a MimeType.");
        }

        writer.WriteStartElement("item");
        WriteElement(writer, "title", episode.Title);
        WriteOptionalItunes(writer, "summary", episode.Summary);
        WriteElement(writer, "description", episode.Description ?? episode.Summary ?? string.Empty);

        if (!string.IsNullOrWhiteSpace(episode.Link))
        {
            WriteElement(writer, "link", episode.Link);
        }

        writer.WriteStartElement("enclosure");
        writer.WriteAttributeString("url", episode.EnclosureUrl);
        writer.WriteAttributeString("type", episode.MimeType);
        writer.WriteAttributeString("length", episode.ByteLength.ToString());
        writer.WriteEndElement();

        WriteElement(writer, "pubDate", RssFormatting.FormatPubDate(episode.PublishDate));
        WriteOptionalItunes(writer, "author", episode.Author);

        var duration = episode.DurationFormatted;
        if (string.IsNullOrWhiteSpace(duration) && episode.DurationMs.HasValue)
        {
            duration = RssFormatting.FormatDuration(episode.DurationMs.Value);
        }

        if (!string.IsNullOrWhiteSpace(duration))
        {
            WriteItunes(writer, "duration", duration);
        }

        WriteItunes(writer, "explicit", RssFormatting.NormalizeExplicit(episode.Explicit));

        if (!string.IsNullOrWhiteSpace(episode.ImageUrl))
        {
            writer.WriteStartElement("itunes", "image", ItunesNamespace);
            writer.WriteAttributeString("href", episode.ImageUrl);
            writer.WriteEndElement();
        }

        if (!string.IsNullOrWhiteSpace(episode.EpisodeType))
        {
            WriteItunes(writer, "episodeType", episode.EpisodeType);
        }

        if (episode.SeasonNumber.HasValue)
        {
            WriteItunes(writer, "season", episode.SeasonNumber.Value.ToString());
        }

        if (episode.EpisodeNumber.HasValue)
        {
            WriteItunes(writer, "episode", episode.EpisodeNumber.Value.ToString());
        }

        writer.WriteStartElement("guid");
        writer.WriteAttributeString("isPermaLink", "false");
        writer.WriteString(episode.Guid);
        writer.WriteEndElement();

        if (!string.IsNullOrWhiteSpace(episode.ChaptersUrl))
        {
            writer.WriteStartElement("podcast", "chapters", PodcastNamespace);
            writer.WriteAttributeString("url", episode.ChaptersUrl);
            writer.WriteAttributeString("type", "application/json");
            writer.WriteEndElement();
        }

        writer.WriteEndElement(); // item
    }

    private static void WriteElement(XmlWriter writer, string name, string? value)
    {
        writer.WriteElementString(name, value ?? string.Empty);
    }

    private static void WriteItunes(XmlWriter writer, string localName, string value)
    {
        writer.WriteElementString("itunes", localName, ItunesNamespace, value);
    }

    private static void WriteOptionalItunes(XmlWriter writer, string localName, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            WriteItunes(writer, localName, value);
        }
    }
}
