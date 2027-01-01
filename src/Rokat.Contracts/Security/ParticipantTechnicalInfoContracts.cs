using Rokat.Contracts.Operations;
using Rokat.Contracts.Realtime;

namespace Rokat.Contracts.Security;

public sealed record ParticipantTechnicalInfoDto(
    Guid UserId,
    string DisplayName,
    DateTimeOffset? JoinedAt,
    DateTimeOffset? LastSeenAt,
    PresenceStatus Presence,
    string? ClientVersion,
    ParticipantVoiceInfoDto? Voice,
    IReadOnlyList<ProfileDeviceDto>? Devices,
    ParticipantStorageDto Storage,
    IReadOnlyList<ParticipantRestrictionDto> Restrictions);

public sealed record ParticipantVoiceInfoDto(
    Guid ChannelId,
    string ChannelName,
    string Identity,
    string MicState,
    bool IsDeafened,
    IReadOnlyList<string> PublishedSources);

public sealed record ParticipantStorageDto(
    long TotalBytes,
    long FileCount,
    long MessageCount,
    IReadOnlyList<AdminStorageCategoryDto> Categories);

public sealed record ParticipantRestrictionDto(
    string Kind,
    Guid? ChannelId,
    string? ChannelName,
    DateTimeOffset? ExpiresAt,
    string? Reason);
