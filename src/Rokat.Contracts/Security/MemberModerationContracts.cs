using Rokat.Contracts.Channels;
using Rokat.Contracts.Media;

namespace Rokat.Contracts.Security;

public sealed record MemberModerationContextDto(
    ChannelPermission Permissions,
    IReadOnlyList<MemberVoiceTargetDto> VoiceRooms,
    IReadOnlyList<MemberMoveChannelDto> Destinations);

public sealed record MemberVoiceTargetDto(Guid ChannelId, string Name, Guid AdmissionId,
    bool CanMute, bool CanMove, IReadOnlyList<VoiceRestrictionResponse> MicrophoneRestrictions);

public sealed record MemberMoveChannelDto(Guid ChannelId, string Name);

public sealed record MemberKickRequest(Guid RequestId);
public sealed record RemoveMemberRequest(Guid RequestId);
public sealed record MemberBanRequest(Guid RequestId, DateTimeOffset? ExpiresAt, string? Reason);
public sealed record MoveMemberVoiceRequest(Guid RequestId, Guid AdmissionId, Guid SourceChannelId, Guid DestinationChannelId);
public sealed record MemberMicrophoneRequest(Guid RequestId, Guid AdmissionId, Guid ChannelId, bool Muted);
