using System.Text.Json.Serialization;
using Rokat.Contracts.Bots;
using Rokat.Contracts.Files;

namespace Rokat.Contracts.Channels;

/// <summary>Represents one persisted message returned by history or a send confirmation.</summary>
public sealed record MessageDto(
    Guid MessageId,
    Guid ChannelId,
    long Sequence,
    Guid AuthorId,
    string AuthorDisplayName,
    string? Content,
    DateTimeOffset CreatedAt,
    DateTimeOffset? EditedAt,
    long Version,
    bool IsDeleted,
    Guid ClientMessageId,
    long AuthorAvatarVersion = 0,
    ReplyPreviewDto? ReplyPreview = null,
    IReadOnlyList<ReactionSummaryDto>? Reactions = null,
    IReadOnlyList<FileAttachmentDto>? Attachments = null,
    MessageKind Kind = MessageKind.Text,
    PollDto? Poll = null,
    VoiceMessageDto? Voice = null,
    IReadOnlyList<Guid>? MentionedProfileIds = null,
    bool UseMarkdown = true,
    bool HasRemovedAttachments = false,
    Guid? AutoModEventId = null,
    bool IsBot = false, BotMessageContentDto? BotContent = null, Guid? BotInstallationId = null,
    Guid? BotSourceId = null, bool IsWebhook = false, long? BotSourceVersion = null)
{
    /// <summary>Direct references fixed for this version, independent of notification recipients.</summary>
    public IReadOnlyList<MessageProfileMentionDto>? ProfileMentions { get; init; }
}

/// <summary>Identifies a profile by its original UTF-16 range in message content, including the leading @.</summary>
public sealed record MessageProfileMentionDto(int Offset, int Length, Guid ProfileId);

/// <summary>Requests an idempotent message creation for one text channel.</summary>
public sealed record SendMessageRequest(
    Guid RequestId,
    Guid ChannelId,
    Guid ClientMessageId,
    string? Content = null,
    Guid? ReplyToMessageId = null,
    IReadOnlyList<Guid>? AttachmentIds = null,
    VoiceMessageInput? Voice = null);

/// <summary>Returns the committed message for a send request.</summary>
public sealed record SendMessageResult(MessageDto Message);

/// <summary>Returns one cursor page of channel history ordered by message sequence.</summary>
public sealed record HistoryResponse(
    IReadOnlyList<MessageDto> Messages,
    bool HasMore,
    long? NextBefore,
    long CurrentSequence = 0,
    long? NextAfter = null);

/// <summary>Represents one durable channel event delivered live or during replay.</summary>
public sealed record ChannelEventDto(
    Guid EventId,
    Guid ScopeId,
    long ScopeSequence,
    ChannelEventType Type,
    MessageDto? Message,
    ManagedChannelDto? Channel = null,
    long? PermissionRevision = null,
    ReactionEventDto? Reaction = null,
    Guid? RelatedMessageId = null,
    Guid? ForumPostId = null,
    bool ForumPostDeleted = false,
    bool? NotificationTarget = null)
{
    /// <summary>Refreshes an existing unread mention without publishing another message.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ForumMessageMentionsDto? ForumMessageMentions { get; init; }
}

/// <summary>Reports the current reader's mention status for one version of a message in the topic.</summary>
public sealed record ForumMessageMentionsDto(long MessageSequence, long MessageVersion, bool IsMentioned);

/// <summary>Returns one cursor page of channel events.</summary>
public sealed record EventReplayResponse(
    IReadOnlyList<ChannelEventDto> Events,
    bool HasMore,
    long? NextAfter,
    long CurrentSequence);

/// <summary>Requests an edit of a message using optimistic version checking.</summary>
public sealed record EditMessageRequest(
    Guid RequestId,
    Guid ChannelId,
    Guid MessageId,
    long ExpectedVersion,
    string Content,
    IReadOnlyList<Guid>? RemovedAttachmentIds = null);

/// <summary>Confirms an edited message and its new version.</summary>
public sealed record EditMessageResult(MessageDto Message);

/// <summary>Requests deletion of a message using optimistic version checking.</summary>
public sealed record DeleteMessageRequest(
    Guid RequestId,
    Guid ChannelId,
    Guid MessageId,
    long ExpectedVersion,
    bool Moderator = false);

/// <summary>Confirms a deleted message and its durable tombstone version.</summary>
public sealed record DeleteMessageResult(MessageDto Message);

/// <summary>Signals a durable message edit to subscribed clients.</summary>
public sealed record MessageEdited(Guid EventId, Guid ScopeId, long ScopeSequence, MessageDto Message);

/// <summary>Signals a durable message tombstone to subscribed clients.</summary>
public sealed record MessageDeleted(Guid EventId, Guid ScopeId, long ScopeSequence, MessageDto Message);

/// <summary>Contains safe source-message data rendered above a reply.</summary>
public sealed record ReplyPreviewDto(
    Guid MessageId,
    Guid? AuthorId,
    string? AuthorDisplayName,
    long AuthorAvatarVersion,
    string? Content,
    bool IsDeleted,
    bool IsUnavailable,
    IReadOnlyList<FileAttachmentDto>? Attachments = null,
    bool IsBot = false, bool IsWebhook = false)
{
    /// <summary>Version of the quoted message, or zero when the source is unavailable.</summary>
    public long SourceVersion { get; init; }
}


