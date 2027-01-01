using System.Text.Json.Serialization;
using Rokat.Contracts.Media;

namespace Rokat.Contracts.Channels;

/// <summary>Signals a durable channel structure change.</summary>
public sealed record ChannelChanged(Guid EventId, Guid ScopeId, long ScopeSequence, ManagedChannelDto Channel);

/// <summary>Describes a channel including its parent and management revision.</summary>
public sealed record ManagedChannelDto(
    Guid Id,
    string Name,
    ChannelType Type,
    Guid? ParentId,
    int Position,
    bool IsArchived,
    long Version,
    int? MaxParticipants = null,
    int MicrophoneBitrateKbps = 64,
    bool IsAfk = false,
    bool IsTemporary = false,
    Guid? TemporaryOwnerId = null,
    bool IsAnnouncement = false,
    string? IconKey = null);

/// <summary>Requests creation of a channel, forum or category with its initial configuration.</summary>
public sealed record CreateChannelRequest(
    Guid RequestId,
    string Name,
    ChannelType Type,
    Guid? ParentId,
    int Position,
    string? IconKey = null)
{
    /// <summary>Applies role overrides in the same transaction that creates the channel.</summary>
    public IReadOnlyList<InitialChannelOverwriteDto>? InitialOverwrites { get; init; }

    /// <summary>Configures a voice channel before it becomes visible to participants.</summary>
    public InitialVoiceSettingsDto? InitialVoiceSettings { get; init; }
}

/// <summary>Initial voice capacity (null for unlimited) and microphone bitrate in kilobits per second.</summary>
public sealed record InitialVoiceSettingsDto(int? MaxParticipants, int MicrophoneBitrateKbps);

/// <summary>Sets the permissions for one role before the channel becomes visible.</summary>
public sealed record InitialChannelOverwriteDto(Guid RoleId, ChannelPermission Allow, ChannelPermission Deny);

/// <summary>Requests creating a root category.</summary>
public sealed record CreateCategoryRequest(Guid RequestId, string Name, int Position);

/// <summary>Requests changing channel structure with optimistic version checking.</summary>
public sealed record UpdateChannelRequest(
    Guid RequestId,
    Guid ChannelId,
    string Name,
    Guid? ParentId,
    int Position,
    long ExpectedVersion,
    ChannelIconUpdateDto? Icon = null)
{
    /// <summary>Replaces voice capacity and bitrate in the same transaction as the channel details.</summary>
    public ChannelVoiceUpdateDto? VoiceSettings { get; init; }

    /// <summary>Changes only the specified roles, checking each override revision.</summary>
    public IReadOnlyList<ChannelOverwriteUpdateDto>? OverwriteChanges { get; init; }
}

/// <summary>Sets voice capacity (null for unlimited) and microphone bitrate in kilobits per second.</summary>
public sealed record ChannelVoiceUpdateDto(int? MaxParticipants, int MicrophoneBitrateKbps)
{
    // An explicit null removes the limit. A missing field must never remove it.
    [JsonRequired] public int? MaxParticipants { get; init; } = MaxParticipants;
    [JsonRequired] public int MicrophoneBitrateKbps { get; init; } = MicrophoneBitrateKbps;
}

/// <summary>Two empty masks restore inheritance. A new override has expected version zero.</summary>
public sealed record ChannelOverwriteUpdateDto(Guid RoleId, ChannelPermission Allow, ChannelPermission Deny, long ExpectedVersion)
{
    // A partial payload must not turn into an inheritance reset or a new rule.
    [JsonRequired] public Guid RoleId { get; init; } = RoleId;
    [JsonRequired] public ChannelPermission Allow { get; init; } = Allow;
    [JsonRequired] public ChannelPermission Deny { get; init; } = Deny;
    [JsonRequired] public long ExpectedVersion { get; init; } = ExpectedVersion;
}

/// <summary>Changes the channel icon. A null key restores the default.</summary>
public sealed record ChannelIconUpdateDto(string? IconKey = null);

/// <summary>Requests archiving an existing channel or empty category.</summary>
public sealed record ArchiveChannelRequest(Guid RequestId, Guid ChannelId, long ExpectedVersion);

/// <summary>Requests restoring an archived channel or category.</summary>
public sealed record RestoreChannelRequest(Guid RequestId, Guid ChannelId, long ExpectedVersion);

/// <summary>Permanently removes the specified revision of a text or voice channel or category.</summary>
public sealed record DeleteChannelRequest(Guid RequestId, long ExpectedVersion);

/// <summary>Confirms a channel management operation.</summary>
public sealed record ChannelMutationResult(ManagedChannelDto Channel)
{
    /// <summary>Returns the saved revisions of submitted role overrides, excluding removals.</summary>
    public IReadOnlyList<ChannelRoleOverwriteDto>? UpdatedOverwrites { get; init; }
}

/// <summary>Creates a voice room and immediately admits its author.</summary>
public sealed record CreateTemporaryRoomRequest(Guid RequestId, string Name, Guid? ExpectedExistingSessionId = null);

/// <summary>Returns the room and its author's initial media admission.</summary>
public sealed record CreateTemporaryRoomResponse(ManagedChannelDto Channel, MediaSessionGrantResponse Grant);

/// <summary>Removes a temporary voice room and all of its chat data.</summary>
public sealed record DeleteTemporaryRoomRequest(Guid RequestId);
