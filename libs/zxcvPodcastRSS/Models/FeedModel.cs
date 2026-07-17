namespace zxcvPodcastRSS.Models;

/// <summary>
/// The Feed containing Podcast information.
/// </summary>
public class FeedModel
{
    private string _language = "en-us";
    private string _explicit = "no";
    private string? _imageUrl;
    private string? _selfLink;

    public string? Title { get; set; }

    public string? Link { get; set; }

    public string? Subtitle { get; set; }

    public string? Author { get; set; }

    public string? Summary { get; set; }

    public string? Description { get; set; }

    public string? OwnerName { get; set; }

    public string? OwnerEmail { get; set; }

    public string? Category { get; set; }

    public string Explicit
    {
        get => _explicit;
        set => _explicit = value;
    }

    public string? ImageURL
    {
        get => _imageUrl;
        set => _imageUrl = value;
    }

    /// <summary>
    /// Correct spelling for channel language (replaces Languague typo).
    /// </summary>
    public string Language
    {
        get => _language;
        set => _language = value;
    }

    /// <summary>
    /// Obsolete typo kept for source compatibility. Prefer <see cref="Language"/>.
    /// </summary>
    [Obsolete("Use Language instead.")]
    public string Languague
    {
        get => Language;
        set => Language = value;
    }

    /// <summary>
    /// Optional self-referencing feed URL for atom:link rel=self.
    /// </summary>
    public string? SelfLink
    {
        get => _selfLink;
        set => _selfLink = value;
    }
}
