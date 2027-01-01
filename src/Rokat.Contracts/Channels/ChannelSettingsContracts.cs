namespace Rokat.Contracts.Channels;

/// <summary>Contains only channel-wide settings and its explicit common overwrite, independent of the requesting profile's roles.</summary>
public sealed record ChannelSettingsDto(
    Guid ChannelId,
    long Version,
    ChannelType Type,
    bool IsArchived,
    ChannelPermission CommonDeniedPermissions,
    int? MaxParticipants = null,
    int? MicrophoneBitrateKbps = null,
    int? EffectiveMicrophoneBitrateKbps = null,
    bool MicrophoneLimitedByServer = false);
