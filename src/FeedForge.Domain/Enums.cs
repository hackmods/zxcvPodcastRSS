namespace FeedForge.Domain;

public enum ExplicitLevel
{
    No = 0,
    Yes = 1,
    Clean = 2
}

public enum PublishState
{
    Draft = 0,
    Processing = 1,
    Ready = 2,
    Failed = 3
}

public enum MediaVariant
{
    Master = 0,
    AudioMp3 = 1,
    AudioM4a = 2,
    VideoMp4 = 3
}

public enum EpisodeType
{
    Full = 0,
    Trailer = 1,
    Bonus = 2
}

public enum IngestJobState
{
    Queued = 0,
    Running = 1,
    Succeeded = 2,
    Failed = 3
}

public enum AccessMode
{
    Unlisted = 0,
    Public = 1,
    Private = 2
}
