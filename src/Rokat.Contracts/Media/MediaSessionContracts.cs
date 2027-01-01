using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rokat.Contracts.Media;

public sealed record EnterMediaSessionRequest(Guid RequestId, Guid ChannelId, Guid? ExpectedExistingSessionId = null);

public sealed record CurrentMediaSessionResponse(Guid SessionId, Guid ChannelId, string ChannelName,
    Guid DeviceId, string DeviceName);

public sealed record LeaveMediaSessionRequest(Guid RequestId, Guid SessionId);

public sealed record UpdateVoiceOutputStateRequest(
    Guid RequestId,
    bool IsDeafened,
    string? WatchingScreenIdentity = null);

/// <summary>Requires explicit room permissions and a grant limited to those sources on every transport.</summary>
public sealed record MediaSessionGrantResponse(
    Guid SessionId,
    Guid ChannelId,
    string RoomId,
    string Identity,
    string RoomName,
    string ServerUrl,
    string Token,
    DateTimeOffset ExpiresAt,
    long PasswordVersion,
    [property: JsonRequired] IReadOnlyList<string> PublishSources,
    [property: JsonRequired] IReadOnlyList<string> AllowedPublishSources,
    int MicrophoneBitrateKbps = 64,
    ServerMediaQualityDto? QualityPolicy = null,
    ScreenShareQualityDto? AuthorizedScreenShareQuality = null,
    string? ScreenShareStopReason = null) : IJsonOnDeserialized
{
    void IJsonOnDeserialized.OnDeserialized()
    {
        if (PublishSources is null || AllowedPublishSources is null ||
            AllowedPublishSources.Any(source =>
                source is not ("microphone" or "camera" or "screen_share" or "screen_share_audio")) ||
            PublishSources.Except(AllowedPublishSources, StringComparer.Ordinal).Any())
            throw new JsonException("Invalid media publication permissions.");
    }
}

public sealed record MediaSessionStatusResponse(
    Guid SessionId,
    Guid ChannelId,
    string? RoomId,
    string State,
    bool IsCurrent,
    string? RevocationReason = null,
    bool CanReauthorize = false,
    int MicrophoneBitrateKbps = 64,
    ServerMediaQualityDto? QualityPolicy = null,
    ScreenShareQualityDto? AuthorizedScreenShareQuality = null,
    string? ScreenShareStopReason = null,
    AfkPlacementDto? AfkPlacement = null,
    Guid? MovedToChannelId = null,
    string? MovedToChannelName = null);

public sealed record VoiceParticipantResponse(
    Guid UserId,
    string DisplayName,
    Guid SessionId,
    string Identity,
    long AvatarVersion = 0,
    string MicState = "unknown",
    IReadOnlyList<string>? PublishedSources = null,
    bool IsDeafened = false,
    string? WatchingScreenIdentity = null,
    bool IsBot = false,
    IReadOnlyList<string>? ReceiveSources = null,
    string MediaAccessState = "Active",
    Guid? BotInstallationId = null);

public sealed record VoiceRestrictionResponse(
    Guid Id,
    Guid UserId,
    Guid ChannelId,
    bool DenyJoin,
    IReadOnlyList<string> DeniedPublishSources,
    DateTimeOffset? ExpiresAt,
    string? Reason,
    long Version,
    string? DisplayName = null);

public sealed record VoiceChannelStateResponse(
    Guid ChannelId,
    string? RoomId,
    string State,
    long Permissions,
    IReadOnlyList<VoiceParticipantResponse> Participants,
    IReadOnlyList<VoiceRestrictionResponse> Restrictions,
    int ActiveCount = 0,
    int? MaxParticipants = null,
    int MicrophoneBitrateKbps = 64,
    int EffectiveMicrophoneBitrateKbps = 64,
    int MaximumMicrophoneBitrateKbps = 256,
    Guid Epoch = default,
    long Revision = 0,
    [property: JsonRequired] int VoiceRoomCapacity = 16,
    [property: JsonRequired] int MaximumVoiceParticipantsPerRoom = 16);

public sealed record VoiceChannelPresenceDto(
    Guid ChannelId,
    string? RoomId,
    string State,
    int ActiveCount,
    int? MaxParticipants,
    IReadOnlyList<VoiceParticipantResponse> Participants,
    Guid Epoch = default,
    long Revision = 0);

public sealed record VoicePresenceResponse(IReadOnlyList<VoiceChannelPresenceDto> Channels);

public sealed record VoicePresenceChanged(Guid ChannelId, string? RoomId, VoiceChannelPresenceDto Snapshot);

public sealed record VoicePresenceRevisionDto(Guid ChannelId, Guid Epoch, long Revision);

public sealed record VoicePresenceRevisionsResponse(IReadOnlyList<VoicePresenceRevisionDto> Channels);

public sealed record VoiceChannelSettingsDto(
    Guid ChannelId,
    int? MaxParticipants,
    long Version,
    int MicrophoneBitrateKbps = 64,
    int EffectiveMicrophoneBitrateKbps = 64,
    int MaximumMicrophoneBitrateKbps = 256,
    [property: JsonRequired] int VoiceRoomCapacity = 16,
    [property: JsonRequired] int MaximumVoiceParticipantsPerRoom = 16);

public sealed record UpdateVoiceChannelSettingsRequest(
    Guid RequestId,
    int? MaxParticipants,
    long ExpectedVersion,
    int MicrophoneBitrateKbps = 64);

public enum VoiceModerationAction
{
    Exclude,
    RestrictPublishing,
    LiftRestriction
}

public enum VoiceReentryMode
{
    None,
    Temporary,
    UntilRevoked
}

public sealed record ModerateVoiceRequest(
    Guid RequestId,
    Guid ChannelId,
    Guid UserId,
    VoiceModerationAction Action,
    VoiceReentryMode ReentryMode = VoiceReentryMode.None,
    DateTimeOffset? ExpiresAt = null,
    IReadOnlyList<string>? PublishSources = null,
    string? Reason = null,
    Guid? RestrictionId = null,
    long? ExpectedVersion = null,
    Guid? TargetAdmissionId = null);

public sealed record VoiceModerationResponse(VoiceRestrictionResponse? Restriction);
