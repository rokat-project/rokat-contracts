using System.Text.Json.Serialization;
using System.Text.Json;
using Rokat.Contracts.Bots;

namespace Rokat.Contracts;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotChannelCreateRequest(
    Guid RequestId,
    string Name,
    string Type,
    Guid? ParentId = null,
    int Position = 0);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotChannelEditRequest(
    Guid RequestId,
    long ExpectedVersion,
    string Name,
    Guid? ParentId = null,
    int Position = 0);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotResourceMutationRequest(Guid RequestId, long ExpectedVersion);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotChannelArchiveRequest(Guid RequestId, long ExpectedVersion, bool Archived);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotRoleDefinitionDto(
    Guid Id,
    string Name,
    long Permissions,
    long Version,
    int Position,
    string? Color = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotRoleAssignmentRequest(Guid RequestId, Guid UserId, Guid RoleId, bool Assigned);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotMemberDto(
    Guid Id,
    string DisplayName,
    IReadOnlyList<Guid> RoleIds,
    long ProfileVersion,
    string? AboutMe = null,
    string? CustomStatus = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotMemberModerationRequest(
    Guid RequestId,
    string Action,
    string Reason,
    DateTimeOffset? Until = null,
    Guid? ChannelId = null,
    long? ExpectedVersion = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotResourcePageDto<T>(IReadOnlyList<T> Items, string? NextCursor);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotSelectedFileDto(
    Guid GrantId,
    Guid FileId,
    string Name,
    string ContentType,
    long Size,
    DateTimeOffset ExpiresAt, bool AllowPublication = false);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotResourceEventDto(
    Guid EventId,
    Guid ScopeId,
    long ScopeSequence,
    string Type,
    long ResourceVersion,
    DateTimeOffset OccurredAt,
    JsonElement Payload);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotResourceEventsDto(
    IReadOnlyList<BotResourceEventDto> Events,
    long NextAfter,
    long CurrentSequence,
    bool HasMore,
    bool SnapshotRequired = false,
    IReadOnlyList<BotResourceEventDto>? EphemeralEvents = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotResourceSnapshotDto(Guid ScopeId, long CurrentSequence, JsonElement Resources);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record IncomingWebhookDto(
    Guid Id,
    Guid ProfileId,
    Guid ChannelId,
    string Name,
    bool Enabled,
    bool AllowFiles,
    bool AllowRichContent,
    bool AllowMentions,
    long Version,
    DateTimeOffset CreatedAt,
    long AvatarVersion = 0,
    bool HasAvatar = false,
    long ProfileVersion = 1);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CreateIncomingWebhookRequest(
    Guid RequestId,
    Guid ChannelId,
    string Name,
    bool AllowFiles = false,
    bool AllowRichContent = false,
    bool AllowMentions = false);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateIncomingWebhookRequest(
    Guid RequestId,
    long ExpectedVersion,
    string Name,
    bool Enabled,
    bool AllowFiles = false,
    bool AllowRichContent = false,
    bool AllowMentions = false);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record IncomingWebhookSecretDto(IncomingWebhookDto Webhook, string Endpoint, string Secret);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ExecuteIncomingWebhookRequest(
    Guid RequestId,
    string Content,
    IReadOnlyList<Guid>? AttachmentIds = null,
    Guid? ReplyToMessageId = null,
    BotMessageContentDto? Message = null, BotAllowedMentionsDto? AllowedMentions = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record IncomingWebhookUploadRequest(
    Guid RequestId,
    string FileName,
    string? ContentType,
    long ExpectedLength);


public sealed record BotVoiceParticipantDto(Guid Id, string DisplayName, string MicrophoneState, bool ServerMuted, bool IsDeafened, bool IsBot);
public sealed record BotVoiceChannelDto(Guid ChannelId, IReadOnlyList<BotVoiceParticipantDto> Participants);
