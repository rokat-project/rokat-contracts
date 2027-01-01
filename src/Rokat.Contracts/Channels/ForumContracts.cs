using Rokat.Contracts.Files;
using Rokat.Contracts.Security;

namespace Rokat.Contracts.Channels;

public enum ForumSortOrder
{
    LatestActivity = 0,
    CreatedAt = 1,
    ReplyCount = 2,
    ViewCount = 3
}

public enum ForumSortDirection
{
    Descending = 0,
    Ascending = 1
}

public enum ForumPostStateAction
{
    Archive = 0,
    Close = 1,
    Open = 2,
    Pin = 3,
    Unpin = 4,
    Restore = 5
}

public sealed record ForumSettingsDto(
    Guid ForumId,
    string Guidelines,
    ForumSortOrder DefaultSortOrder,
    string? DefaultReactionEmoji,
    int DefaultAutoArchiveMinutes,
    long Version,
    IReadOnlyList<string>? AvailableTags = null);

public sealed record UpdateForumSettingsRequest(
    Guid RequestId,
    long ExpectedVersion,
    string Guidelines,
    ForumSortOrder DefaultSortOrder,
    string? DefaultReactionEmoji,
    int DefaultAutoArchiveMinutes,
    IReadOnlyList<string>? AvailableTags = null);

public sealed record ForumPostDto(
    Guid Id,
    Guid ForumId,
    Guid AuthorId,
    string Title,
    DateTimeOffset CreatedAt,
    DateTimeOffset LastActivityAt,
    long Version,
    Guid FirstMessageId,
    int AutoArchiveMinutes,
    DateTimeOffset? ArchivedAt,
    bool Locked,
    bool IsPinned,
    int ReplyCount,
    ChannelSummary Scope,
    MessageDto? FirstMessage = null,
    Guid? ThumbnailAttachmentId = null,
    FileAttachmentDto? Thumbnail = null,
    IReadOnlyList<string>? Tags = null,
    IReadOnlyList<ForumParticipantDto>? Participants = null,
    int ViewCount = 0)
{
    /// <summary>True when the visible cover is the attachment selected explicitly for the topic.</summary>
    public bool HasCustomThumbnail { get; init; }
}

public sealed record ForumParticipantDto(
    Guid UserId,
    string DisplayName,
    long AvatarVersion,
    bool HasAvatar,
    ProfileCropDto? AvatarCrop = null,
    long ProfileVersion = 0);

public sealed record ForumPostPage(
    IReadOnlyList<ForumPostDto> Posts,
    bool HasMore,
    string? NextCursor,
    IReadOnlyList<string>? AvailableTags = null);

public sealed record CreateForumPostRequest(
    Guid RequestId,
    string Title,
    string? Content = null,
    IReadOnlyList<Guid>? AttachmentIds = null,
    Guid ClientMessageId = default,
    IReadOnlyList<string>? Tags = null);

public sealed record UpdateForumPostRequest(
    Guid RequestId,
    long ExpectedVersion,
    string Title,
    Guid? ThumbnailAttachmentId = null,
    IReadOnlyList<string>? Tags = null)
{
    /// <summary>Leaves the saved cover choice untouched when editing other fields. Omit the attachment ID.</summary>
    public bool PreserveThumbnail { get; init; }
}

public sealed record ChangeForumPostStateRequest(Guid RequestId, long ExpectedVersion, ForumPostStateAction Action);

public sealed record DeleteForumPostRequest(Guid RequestId, long ExpectedVersion);

public sealed record DeleteForumRequest(Guid RequestId, long ExpectedVersion);
