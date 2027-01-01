namespace Rokat.Contracts.Realtime;

/// <summary>Requests starting or stopping transient typing presence.</summary>
public sealed record TypingRequest(Guid RequestId, Guid ChannelId, bool IsTyping);

/// <summary>Notifies subscribers about transient typing presence.</summary>
public sealed record TypingEvent(
    Guid EventId,
    Guid ScopeId,
    long ScopeSequence,
    Guid UserId,
    string DisplayName,
    bool IsTyping,
    DateTimeOffset ExpiresAt);

/// <summary>Requests a keep-alive for a typing or subscription presence.</summary>
public sealed record HeartbeatRequest(Guid RequestId, Guid ChannelId);

/// <summary>Renews channel leases in one transport request while reporting per-channel admission failures.</summary>
public sealed record ChannelHeartbeatStatus(Guid ChannelId, string? ErrorCode = null);

/// <summary>Describes an online participant of a privately readable text channel.</summary>
public sealed record ChannelParticipantDto(Guid UserId, string DisplayName, DateTimeOffset ExpiresAt);

/// <summary>Contains the current transient presence snapshot for one readable text channel.</summary>
public sealed record ChannelParticipantsResponse(Guid ChannelId, IReadOnlyList<ChannelParticipantDto> Participants);

/// <summary>Renews one participant's private channel presence without fetching the full participant list.</summary>
public sealed record ChannelParticipantChanged(Guid ChannelId, ChannelParticipantDto Participant);

/// <summary>Renews coalesced participant leases for one channel in a single private realtime delivery.</summary>
public sealed record ChannelParticipantsChanged(Guid ChannelId, IReadOnlyList<ChannelParticipantDto> Participants);

/// <summary>Updates the authenticated profile's last-seen timestamp.</summary>
public sealed record PresenceHeartbeatRequest(Guid RequestId, bool IsActive = true);

/// <summary>Confirms a presence heartbeat accepted by the server.</summary>
public sealed record PresenceHeartbeatResponse(
    DateTimeOffset LastSeenAt,
    PresenceStatus Presence = PresenceStatus.Online,
    PresenceStatus SelectedPresence = PresenceStatus.Online,
    int AwayTimeoutMinutes = 15);
