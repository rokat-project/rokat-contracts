using System.Text.Json.Serialization;
using Rokat.Contracts.Channels;
using Rokat.Contracts.Files;

namespace Rokat.Contracts.Bots;

public sealed record BotLimitsDto(int MaximumCommands = 50, int MaximumContentLength = 4000,
    int MaximumCards = 5, int MaximumCardFields = 20, int MaximumComponentRows = 5,
    int MaximumButtonsPerRow = 5, int MaximumSelectOptions = 25,
    int MaximumEnvelopeBytes = 65536, int MaximumJsonDepth = 8,
    int MaximumCommandParameters = 25, int MaximumFormFields = 10,
    int MaximumChoiceOptions = 25, int MaximumSelectionPage = 25, int MaximumNoticeLength = 300);

/// <summary>Describes the supported V1 protocol independently of installation permissions.</summary>
public static class BotFeatures
{
    public const int SchemaVersion = 1;
    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly([
        "updates.signalr", "messages.rich", "messages.callbacks", "files.selected",
        "polls", "pins", "channels.manage", "members.manage", "roles.assign",
        "updates", "voice.audio.send", "voice.read", "integrations.incomingWebhooks",
        "commands.parameters", "commands.context", "components.resources", "interactions.forms",
        "interactions.prompts", "interactions.notices", "messages.allowedMentions"
    ]);
}

public sealed record BotCardFieldDto(string Name, string Value, bool Inline = false);
public sealed record BotCardDto(string? Title = null, string? Description = null,
    IReadOnlyList<BotCardFieldDto>? Fields = null, Guid? ImageFileId = null,
    Guid? ThumbnailFileId = null, string? Footer = null, string? Color = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotMessageContentDto(string? Text = null, bool UseMarkdown = false,
    IReadOnlyList<BotCardDto>? Cards = null, IReadOnlyList<Guid>? AttachmentIds = null,
    IReadOnlyList<BotComponentRowDto>? Components = null, DateTimeOffset? ExpiresAt = null, BotAllowedMentionsDto? AllowedMentions = null);
public sealed record BotComponentRowDto(IReadOnlyList<BotComponentDto> Components);
public sealed record BotSelectOptionDto(string Label, string Value, string? Description = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotComponentDto(string ComponentKey, string Type, string Label,
    string Style = "secondary", string? CallbackData = null, string? Url = null,
    IReadOnlyList<BotSelectOptionDto>? Options = null, int MinValues = 1, int MaxValues = 1,
    bool Disabled = false, DateTimeOffset? ExpiresAt = null, BotSelectionFilterDto? SelectionFilter = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotComponentInvokeRequest(Guid RequestId, Guid InstallationId, Guid SourceId,
    string ComponentKey, [property: JsonRequired] long SourceVersion, IReadOnlyList<string>? Values = null,
    BotInvocationContextDto? Context = null);
public sealed record BotMessageDto(Guid Id, Guid InteractionId, string Visibility,
    BotMessageContentDto Message, long Version, DateTimeOffset CreatedAt,
    Guid? PublicMessageId = null, bool Deleted = false, IReadOnlyList<FileAttachmentDto>? Attachments = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotMessageSendRequest(Guid RequestId, BotMessageContentDto Message,
    Guid? ReplyToMessageId = null, Guid? InteractionId = null, string? Visibility = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotMessageEditRequest(Guid RequestId, long ExpectedVersion, BotMessageContentDto Message);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotMessageDeleteRequest(Guid RequestId, long ExpectedVersion);
public sealed record BotMemberTimeoutDto(Guid UserId, DateTimeOffset? Until, long Version);

/// <summary>Carries one event through the SDK's single update handler.</summary>
public sealed record BotUpdateDto(string Type, BotInteractionDto? Interaction = null,
    ChannelEventDto? ChannelEvent = null, BotResourceEventDto? ResourceEvent = null);

public sealed record BotUpdatePageDto(IReadOnlyList<BotUpdateDto> Updates, string NextCursor, bool HasMore = false);
