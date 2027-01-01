using System.Text.Json.Serialization;

namespace Rokat.Contracts.Bots;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotManifestDto(
    int SchemaVersion,
    IReadOnlyList<int> SupportedApiVersions,
    Guid ApplicationId,
    string Name,
    string Description,
    string Developer,
    string Version,
    string InstallationEndpoint,
    IReadOnlyList<string> RequiredPermissions,
    IReadOnlyList<string> OptionalPermissions,
    IReadOnlyList<BotCommandDefinitionDto> Commands);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInstallationIntentDto(
    Guid Id,
    string State,
    string ApplicationOrigin,
    BotManifestDto Manifest,
    string ManifestHash,
    DateTimeOffset ExpiresAt,
    long Version,
    Guid? InstallationId,
    string? ErrorCode,
    string? DisplayName,
    string? CommandNamespace);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInstallationDto(
    Guid Id,
    Guid BotProfileId,
    string DisplayName,
    string CommandNamespace,
    string ApplicationOrigin,
    BotManifestDto Manifest,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<Guid> ChannelIds,
    string State,
    long Version,
    long ProfileVersion,
    Guid InstalledBy,
    DateTimeOffset InstalledAt,
    DateTimeOffset? LastActivityAt,
    bool IsOnline,
    BotManifestDto? ProposedManifest,
    string? ProposedManifestHash = null,
    IReadOnlyList<Guid>? ManageableRoleIds = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CreateBotInstallationRequest(Guid RequestId, string InstallationUrl);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ApproveBotInstallationRequest(
    Guid RequestId,
    long ExpectedVersion,
    string ManifestHash,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<Guid> ChannelIds,
    string DisplayName,
    string CommandNamespace,
    IReadOnlyList<Guid>? ManageableRoleIds = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateBotInstallationRequest(
    Guid RequestId,
    long ExpectedVersion,
    string ManifestHash,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<Guid> ChannelIds,
    IReadOnlyList<Guid>? ManageableRoleIds = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateBotLocalProfileRequest(
    Guid RequestId,
    long ExpectedProfileVersion,
    string DisplayName,
    string CommandNamespace);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInstallationMutationRequest(Guid RequestId, long ExpectedVersion);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotManifestProposalRequest(Guid RequestId, BotManifestDto Manifest);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotOwnProfileUpdateRequest(
    Guid RequestId,
    long ExpectedProfileVersion,
    string? AboutMe,
    string? CustomStatus);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInstallationHandshakeRequest(
    Guid InstallIntentId,
    Guid InstanceId,
    string ServerOrigin,
    string ServerVersion,
    string ManifestHash,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<Guid> ChannelIds,
    DateTimeOffset ExpiresAt,
    int ApiVersion,
    int BotSchemaVersion = 1,
    IReadOnlyList<string>? Features = null,
    BotLimitsDto? Limits = null,
    IReadOnlyList<Guid>? ManageableRoleIds = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInstallationHandshakeResponse(string RemoteRequestId, string CodeChallenge, int ApiVersion);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInstallationExchangeRequest(
    Guid RequestId,
    Guid InstanceId,
    string RemoteRequestId,
    string CodeVerifier,
    Guid CredentialId,
    string Secret);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotInstallationExchangeResponse(
    Guid InstanceId,
    Guid InstallationId,
    Guid BotProfileId,
    Guid CredentialId,
    DateTimeOffset ReceiptExpiresAt);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotTokenRequest(
    Guid InstallationId,
    Guid CredentialId,
    string Secret,
    IReadOnlyList<int> SupportedApiVersions,
    Guid? SessionId = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotTokenResponse(
    string AccessToken,
    Guid SessionId,
    DateTimeOffset ExpiresAt,
    DateTimeOffset ServerTime,
    long AuthorizationGeneration,
    string ServerVersion,
    Guid InstanceId,
    int BotSchemaVersion,
    int ApiVersion,
    IReadOnlyList<string> Features,
    BotLimitsDto Limits);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotCredentialRotationRequest(
    Guid RequestId,
    Guid InstallationId,
    Guid CredentialId,
    string Secret,
    Guid NewCredentialId,
    string NewSecret);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotCredentialRotationResponse(
    Guid CredentialId,
    long AuthorizationGeneration,
    DateTimeOffset ReceiptExpiresAt);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotMeDto(
    BotInstallationDto Installation,
    Guid SessionId,
    DateTimeOffset ExpiresAt,
    DateTimeOffset ServerTime,
    string ServerVersion,
    Guid InstanceId,
    int BotSchemaVersion,
    int ApiVersion,
    IReadOnlyList<string> Features,
    BotLimitsDto Limits,
    string? AboutMe = null,
    string? CustomStatus = null);

/// <summary>Defines the independent permissions understood by BOT API V1.</summary>
public static class BotPermissions
{
    public const string MessagesRead = "messages.read";
    public const string MessagesSend = "messages.send";
    public const string MessagesModerate = "messages.moderate";
    public const string ReactionsWrite = "reactions.write";
    public const string MentionsSend = "mentions.send";
    public const string FilesRead = "files.read";
    public const string FilesWrite = "files.write";
    public const string PollsCreate = "polls.create";
    public const string PollsManage = "polls.manage";
    public const string PinsManage = "pins.manage";
    public const string MembersRead = "members.read";
    public const string RolesAssign = "roles.assign";
    public const string MembersTimeout = "members.timeout";
    public const string MembersKick = "members.kick";
    public const string MembersBan = "members.ban";
    public const string VoiceModerate = "voice.moderate";
    public const string ChannelsCreate = "channels.create";
    public const string ChannelsEdit = "channels.edit";
    public const string ChannelsDelete = "channels.delete";
    public const string ChannelsPermissions = "channels.permissions";
    public const string VoiceConnect = "voice.connect";
    public const string VoiceAudioSend = "voice.audio.send";
    public const string VoiceRead = "voice.read";

    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly([
        MessagesRead, MessagesSend, MessagesModerate, ReactionsWrite, MentionsSend, FilesRead, FilesWrite, PollsCreate,
        PollsManage, PinsManage, MembersRead, RolesAssign, MembersTimeout, MembersKick, MembersBan, VoiceModerate,
        ChannelsCreate, ChannelsEdit, ChannelsDelete, ChannelsPermissions, VoiceConnect, VoiceAudioSend, VoiceRead
    ]);
}
