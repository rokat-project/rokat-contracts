using Rokat.Contracts.Operations;
using Rokat.Contracts.Security;

namespace Rokat.Contracts.Channels;

/// <summary>Describes a channel visible to the authenticated profile.</summary>
public sealed record ChannelSummary(
    Guid Id,
    string Name,
    ChannelType Type,
    Guid? CategoryId,
    int Position,
    bool IsArchived,
    long Version,
    bool CanRead,
    bool CanSend,
    int? MaxParticipants = null,
    int MicrophoneBitrateKbps = 64,
    ChannelPermission Permissions = ChannelPermission.None,
    ChannelSettingsDto? Settings = null,
    bool IsAfk = false,
    bool IsTemporary = false,
    Guid? TemporaryOwnerId = null,
    bool IsAnnouncement = false,
    string? IconKey = null,
    ChannelPermission? EveryonePermissions = null);

/// <summary>Contains the initial channel snapshot and replay watermarks for a profile.</summary>
public sealed record BootstrapResponse(
    Guid InstanceId,
    Guid UserId,
    IReadOnlyList<ChannelSummary> Channels,
    IReadOnlyDictionary<Guid, long> ScopeWatermarks,
    AutoModSettingsDto AutoModSettings,
    ChannelPermission ServerPermissions = ChannelPermission.None,
    Guid? StartTextChannelId = null,
    ServerAppearanceDto? ServerAppearance = null,
    ProfileDto? Profile = null,
    ServerInfoResponse? ServerInfo = null,
    ChannelPermission? EveryoneServerPermissions = null);
