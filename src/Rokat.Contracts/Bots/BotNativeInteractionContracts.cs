using System.Text.Json;
using System.Text.Json.Serialization;
using Rokat.Contracts.Channels;

namespace Rokat.Contracts.Bots;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotAllowedMentionsDto(IReadOnlyList<Guid>? UserIds = null,
    IReadOnlyList<Guid>? RoleIds = null, bool Everyone = false);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotSelectionFilterDto(bool ExcludeBots = false, IReadOnlyList<ChannelType>? ChannelTypes = null,
    IReadOnlyList<Guid>? AllowedIds = null, IReadOnlyList<Guid>? RoleIds = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotCommandChoiceDto(string Label, JsonElement Value);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotCommandParameterDto(string Name, string Description, string Type, bool Required = false,
    IReadOnlyList<BotCommandChoiceDto>? Choices = null, double? MinNumber = null, double? MaxNumber = null,
    int? MinLength = null, int? MaxLength = null, int MinValues = 0, int MaxValues = 1,
    BotSelectionFilterDto? SelectionFilter = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotFormFieldDto(string Key, string Label, string Type, bool Required = false,
    string? Description = null, string? Placeholder = null, JsonElement? InitialValue = null,
    IReadOnlyList<BotSelectOptionDto>? Options = null, int? MinLength = null, int? MaxLength = null,
    double? MinNumber = null, double? MaxNumber = null, int MinValues = 0, int MaxValues = 1,
    BotSelectionFilterDto? SelectionFilter = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotFormDto(string Title, IReadOnlyList<BotFormFieldDto> Fields,
    string? SubmitLabel = null, string? CallbackData = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotPromptDto(string Text, string? Placeholder = null, bool AllowAttachments = false, string? CallbackData = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotNoticeDto(string Text, string Style = "info", Guid Id = default);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInteractionInputDto(IReadOnlyDictionary<string, JsonElement>? Values = null,
    string? Text = null, IReadOnlyList<Guid>? AttachmentIds = null,
    IReadOnlyDictionary<string, IReadOnlyList<BotSelectionOptionDto>>? ResolvedValues = null, string? CallbackData = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInteractionPresentationRequest(Guid RequestId, long ExpectedVersion,
    BotFormDto? Form = null, BotPromptDto? Prompt = null, BotNoticeDto? Notice = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInteractionSubmitRequest(Guid RequestId, long ExpectedVersion,
    IReadOnlyDictionary<string, JsonElement>? Values = null, string? Text = null,
    IReadOnlyList<Guid>? AttachmentIds = null, bool AllowSelectedFilePublication = false,
    bool AllowInputPublication = false);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotSelectionQueryRequest(Guid InstallationId, Guid ChannelId, string Kind, string FieldKey,
    string? CommandKey = null, Guid? InteractionId = null, Guid? SourceId = null,
    string Query = "", int Offset = 0, int Limit = 25)
{
    public const int MaximumQueryLength = 128;
}
public sealed record BotSelectionOptionDto(Guid Id, string Name, string Kind, ChannelType? ChannelType = null, bool IsBot = false);
public sealed record BotSelectionPageDto(IReadOnlyList<BotSelectionOptionDto> Items, bool HasMore, int NextOffset);
