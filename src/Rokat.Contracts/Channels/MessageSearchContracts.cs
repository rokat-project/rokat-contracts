using System.Text.Json.Serialization;

namespace Rokat.Contracts.Channels;

/// <summary>One authorized match with an inert text excerpt and current channel and file indicators.</summary>
public sealed record MessageSearchHit(
    Guid MessageId,
    Guid ChannelId,
    string ChannelName,
    string AuthorDisplayName,
    string Preview,
    DateTimeOffset CreatedAt,
    Guid? ForumId = null)
{
    /// <summary>Whether the channel, topic or containing forum is archived.</summary>
    [JsonRequired]
    public bool IsArchived { get; init; }

    /// <summary>Whether any file attachment remains on the matching message.</summary>
    [JsonRequired]
    public bool HasAttachments { get; init; }
}

public sealed record MessageSearchResponse(
    IReadOnlyList<MessageSearchHit> Messages,
    string? NextCursor,
    bool IsComplete);
