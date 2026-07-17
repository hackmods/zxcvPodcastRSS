using System.Text;
using System.Xml;

namespace zxcvPodcastRSS.Emitters;

public sealed record OpmlOutline(string Title, string XmlUrl, string? HtmlUrl = null);

public static class OpmlEmitter
{
    public static string Render(string title, IEnumerable<OpmlOutline> outlines)
    {
        var settings = new XmlWriterSettings
        {
            Encoding = new UTF8Encoding(false),
            Indent = true,
            OmitXmlDeclaration = false,
            NewLineChars = "\n"
        };

        using var sw = new Utf8StringWriter();
        using (var writer = XmlWriter.Create(sw, settings))
        {
            writer.WriteStartDocument();
            writer.WriteStartElement("opml");
            writer.WriteAttributeString("version", "2.0");
            writer.WriteStartElement("head");
            writer.WriteElementString("title", title);
            writer.WriteElementString("dateCreated", DateTimeOffset.UtcNow.ToString("r"));
            writer.WriteEndElement();
            writer.WriteStartElement("body");
            foreach (var outline in outlines)
            {
                writer.WriteStartElement("outline");
                writer.WriteAttributeString("text", outline.Title);
                writer.WriteAttributeString("title", outline.Title);
                writer.WriteAttributeString("type", "rss");
                writer.WriteAttributeString("xmlUrl", outline.XmlUrl);
                if (!string.IsNullOrWhiteSpace(outline.HtmlUrl))
                {
                    writer.WriteAttributeString("htmlUrl", outline.HtmlUrl);
                }

                writer.WriteEndElement();
            }

            writer.WriteEndElement();
            writer.WriteEndElement();
            writer.WriteEndDocument();
        }

        return sw.ToString();
    }

    private sealed class Utf8StringWriter : StringWriter
    {
        public override Encoding Encoding => new UTF8Encoding(false);
    }
}
