namespace Rokat.Contracts.Channels;

/// <summary>Defines the bounded image and JSON envelope accepted for local server emoji uploads.</summary>
public static class ServerEmojiLimits
{
    public const int MaximumUploadBytes = 256 * 1024;
    public const int MaximumDimension = 128;
    public const long MaximumGifWorkUnits = 24L * 1024 * 1024;
    public const int GifFrameMetadataWorkUnits = 1024;
    public const long GifHeavyWorkThreshold = 10L * 1024 * 1024;
    public static TimeSpan GifQueueTimeout => TimeSpan.FromSeconds(5);
    public static TimeSpan GifProcessingTimeout => TimeSpan.FromSeconds(5);
    public const int MaximumJsonUploadBytes = 4 * ((MaximumUploadBytes + 2) / 3) + 1024;
}

public sealed record ServerEmojiDto(
    Guid Id,
    string Name,
    Guid FileId,
    string ContentType,
    long Size,
    int Width,
    int Height,
    bool IsAnimated,
    long Version,
    DateTimeOffset? DeletedAt)
{
    public string ReactionKey => $":server:{Id:N}:";
}

public sealed record ServerEmojiCatalogDto(IReadOnlyList<ServerEmojiDto> Emojis);

public sealed record UploadServerEmojiRequest(Guid RequestId, string Name, byte[] Content);

public sealed record DeleteServerEmojiRequest(Guid RequestId, long ExpectedVersion);

public sealed record RenameServerEmojiRequest(Guid RequestId, string Name, long ExpectedVersion);
