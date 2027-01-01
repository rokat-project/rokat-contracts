using System.Text.Json;
using System.Text.Json.Serialization;
using Rokat.Contracts.Channels;

namespace Rokat.Contracts.Bots;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotCommandDefinitionDto(string Key, string Description, string? Usage = null,
    IReadOnlyList<BotCommandParameterDto>? Parameters = null);

public sealed record BotCommandCatalogEntryDto(Guid InstallationId, Guid BotProfileId, string DisplayName,
    string CommandNamespace, BotCommandDefinitionDto Command, bool Online, bool CanRespondPublicly);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInteractionRequest(Guid RequestId, Guid InstallationId, string CommandKey,
    Guid ChannelId, string Arguments = "", string Visibility = "Private",
    IReadOnlyList<Guid>? AttachmentIds = null, bool AllowSelectedFilePublication = false, BotInvocationContextDto? Context = null, IReadOnlyDictionary<string, JsonElement>? Parameters = null, bool AllowInputPublication = false);

public sealed record BotInteractionDto(Guid Id, Guid InstallationId, Guid BotProfileId,
    string BotDisplayName, string CommandNamespace, Guid ChannelId, Guid UserId, string UserDisplayName,
    string CommandKey, BotCommandDefinitionDto Command, string Arguments, string Visibility,
    string State, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt, DateTimeOffset ResponseDeadlineAt, long Version,
    string? Content = null, string? ErrorCode = null, Guid? PublicMessageId = null,
    string Kind = "Command", BotMessageContentDto? Message = null,
    IReadOnlyList<BotMessageDto>? Messages = null, string? CallbackData = null,
    IReadOnlyList<string>? Values = null, Guid? SourceId = null,
    string? ComponentKey = null, long? SourceVersion = null, Guid? SourcePublicMessageId = null,
    Guid? OriginInteractionId = null, Guid OperationId = default, Guid RequestId = default,
    BotInvocationContextDto? Context = null, BotInteractionProgressDto? Progress = null,
    BotFormDto? Form = null, BotPromptDto? Prompt = null, BotNoticeDto? Notice = null, BotInteractionInputDto? Input = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInteractionResponseRequest(Guid RequestId, string? Content,
    string? ErrorCode = null, BotMessageContentDto? Message = null, string? Visibility = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInteractionEventDto(Guid EventId, Guid ScopeId, long ScopeSequence, string Type, BotInteractionDto Interaction);

public sealed record BotInteractionChangedNotice(Guid InteractionId);

public sealed record BotInteractionReplayDto(
    IReadOnlyList<BotInteractionEventDto> Events,
    bool HasMore,
    long NextAfter,
    long CurrentSequence);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInteractionSnapshotDto(IReadOnlyList<BotInteractionDto> Interactions, long CurrentSequence);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotBootstrapDto(
    BotMeDto Me,
    IReadOnlyList<ChannelSummary> Channels,
    IReadOnlyList<BotCommandDefinitionDto> Commands,
    IReadOnlyDictionary<Guid, long> ChannelWatermarks,
    long InteractionWatermark,
    DateTimeOffset ServerTime,
    int HeartbeatSeconds = 20,
    int LeaseSeconds = 45,
    string ServerVersion = "",
    int BotSchemaVersion = 1,
    int ApiVersion = 1,
    IReadOnlyList<string>? Features = null,
    BotLimitsDto? Limits = null, string ServerTimeZone = "UTC");

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotHeartbeatRequest(Guid RequestId, IReadOnlyList<Guid> ChannelIds);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotHeartbeatDto(
    DateTimeOffset ServerTime,
    DateTimeOffset LeaseExpiresAt,
    IReadOnlyList<Guid> ChannelIds);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotRenewAuthenticationRequest(Guid RequestId, string AccessToken);


/// <summary>Contains only explicitly shared command targets and presentation preferences.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInvocationContextDto(Guid? TargetMessageId = null, Guid? TargetUserId = null,
    string? SelectedText = null, string? Locale = null, string? TimeZone = null,
    bool AllowSelectedTextPublication = false);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInteractionProgressDto(string Stage, string? Description = null,
    double? Percent = null, int? Completed = null, int? Total = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInteractionProgressRequest(Guid RequestId, long ExpectedVersion, BotInteractionProgressDto Progress);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInteractionCancelRequest(Guid RequestId, long ExpectedVersion);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInteractionCancellationAckRequest(Guid RequestId, long ExpectedVersion);
