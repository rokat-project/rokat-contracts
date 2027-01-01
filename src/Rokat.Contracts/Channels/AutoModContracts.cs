namespace Rokat.Contracts.Channels;

public enum AutoModTrigger
{
    CustomKeywords = 1,
    SimpleSpam = 2,
    Mentions = 3
}

public enum AutoModActionKind
{
    BlockMessage = 1,
    Alert = 2,
    Timeout = 3
}

public sealed record AutoModActionDto(
    AutoModActionKind Kind,
    string? PublicExplanation = null,
    Guid? AlertChannelId = null,
    int? TimeoutSeconds = null);

public sealed record AutoModSpamOptionsDto(
    bool RepeatedText = true,
    int RepeatedTextCount = 3,
    int RepeatedTextWindowSeconds = 30,
    bool Frequency = true,
    int FrequencyCount = 7,
    int FrequencyWindowSeconds = 5,
    bool CrossChannel = true,
    int CrossChannelCount = 4,
    int CrossChannelWindowSeconds = 60,
    bool RepeatedCharacters = true,
    int RepeatedCharactersCount = 50,
    bool Links = true,
    int LinkLimit = 10);

public sealed record AutoModMentionOptionsDto(
    int MentionLimit = 5,
    bool BlockAll = false,
    bool DetectSeries = false,
    int SeriesLimit = 20,
    int SeriesWindowSeconds = 30);

public sealed record AutoModRuleDto(
    Guid Id,
    string Name,
    long Version,
    AutoModTrigger Trigger,
    bool Enabled,
    Guid CreatedBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<string> Keywords,
    IReadOnlyList<string> RegexPatterns,
    IReadOnlyList<string> AllowList,
    IReadOnlyList<Guid> ExemptRoleIds,
    IReadOnlyList<Guid> ExemptChannelIds,
    IReadOnlyList<AutoModActionDto> Actions,
    AutoModSpamOptionsDto? Spam = null,
    AutoModMentionOptionsDto? Mentions = null);

public sealed record AutoModRuleWriteRequest(
    Guid RequestId,
    long? ExpectedVersion,
    string Name,
    AutoModTrigger Trigger,
    bool Enabled,
    IReadOnlyList<string> Keywords,
    IReadOnlyList<string> RegexPatterns,
    IReadOnlyList<string> AllowList,
    IReadOnlyList<Guid> ExemptRoleIds,
    IReadOnlyList<Guid> ExemptChannelIds,
    IReadOnlyList<AutoModActionDto> Actions,
    AutoModSpamOptionsDto? Spam = null,
    AutoModMentionOptionsDto? Mentions = null);

public sealed record AutoModRuleDeleteRequest(Guid RequestId, long ExpectedVersion);

public sealed record AutoModRulesResponse(IReadOnlyList<AutoModRuleDto> Rules);

public sealed record AutoModSettingsDto(bool Enabled, long Version);

public sealed record UpdateAutoModSettingsRequest(
    [property: System.Text.Json.Serialization.JsonRequired]
    Guid RequestId,
    [property: System.Text.Json.Serialization.JsonRequired]
    long ExpectedVersion,
    [property: System.Text.Json.Serialization.JsonRequired]
    bool Enabled);

public sealed record AutoModCatalogDto(
    int MaximumCustomRules = 6,
    int MaximumKeywords = 1000,
    int MaximumRegexPatterns = 10,
    int MaximumAllowList = 100,
    int MaximumExemptRoles = 20,
    int MaximumExemptChannels = 50,
    int MaximumTimeoutSeconds = 2419200,
    IReadOnlyList<AutoModRoleChoiceDto>? Roles = null,
    IReadOnlyList<AutoModChannelChoiceDto>? Channels = null,
    AutoModSettingsDto? Settings = null);

public sealed record AutoModRoleChoiceDto(Guid Id, string Name);

public sealed record AutoModChannelChoiceDto(Guid Id, string Name, ChannelType Type);

public sealed record AutoModMatchDto(
    Guid RuleId,
    long RuleVersion,
    string RuleName,
    string Reason,
    int? Start = null,
    int? Length = null,
    AutoModTrigger? Trigger = null);

public sealed record AutoModTestContextDto(
    int RepeatedTextAttempts = 0,
    int PublicationAttempts = 0,
    int DistinctScopes = 0,
    int SeriesUniqueMentions = 0);

public sealed record AutoModTestRequest(
    Guid ChannelId,
    string Content,
    Guid? RuleId = null,
    AutoModRuleWriteRequest? Draft = null,
    AutoModTestContextDto? Context = null);

public sealed record AutoModTestResultDto(
    bool Blocked,
    IReadOnlyList<AutoModMatchDto> Matches,
    IReadOnlyList<AutoModActionDto> Actions);

public sealed record AutoModActionResultDto(AutoModActionKind Kind, string Status, Guid? AlertChannelId = null);

public sealed record AutoModEventDto(
    Guid Id,
    DateTimeOffset CreatedAt,
    Guid UserId,
    Guid ChannelId,
    string EventType,
    Guid RequestId,
    Guid? MessageId,
    bool Blocked,
    IReadOnlyList<AutoModMatchDto> Matches,
    IReadOnlyList<AutoModActionResultDto> Actions,
    string? Content,
    bool ContentHidden,
    bool FalsePositive,
    string? Comment,
    long Version);

public sealed record AutoModEventPageDto(IReadOnlyList<AutoModEventDto> Events, string? NextCursor);

public sealed record AutoModFalsePositiveRequest(
    Guid RequestId,
    long ExpectedVersion,
    bool FalsePositive,
    string? Comment);

public sealed record AutoModRetentionDto(int RetentionDays, long Version);

public sealed record AutoModRetentionRequest(Guid RequestId, long ExpectedVersion, int RetentionDays);

public sealed record MemberTimeoutDto(
    Guid UserId,
    DateTimeOffset? ExpiresAt,
    string? Reason,
    string? Source,
    long Version);

public sealed record MemberTimeoutRequest(
    Guid RequestId,
    long ExpectedVersion,
    DateTimeOffset? ExpiresAt,
    string? Reason);
