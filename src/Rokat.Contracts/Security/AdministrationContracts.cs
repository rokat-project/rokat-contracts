using Rokat.Contracts.Channels;

namespace Rokat.Contracts.Security;

public sealed record AdministrationAccessDto(bool IsCreator, ChannelPermission Permissions,
    [property: System.Text.Json.Serialization.JsonRequired] PasswordRemovalVisibilityDto? VisibilityWithoutPassword = null);

/// <summary>Shows password managers which public channels can be used after removing the shared password.</summary>
public sealed record PasswordRemovalVisibilityDto(bool Recommendations, bool Publication);

public sealed record ServerPasswordChangeRequest(Guid RequestId, string? Password, bool RevokeExistingSessions);

public sealed record ServerNameChangeRequest(Guid RequestId, string Name);

public sealed record ServerStartTextChannelChangeRequest(Guid RequestId, Guid? StartTextChannelId);

public sealed record ServerStartTextChannelResponse(Guid? StartTextChannelId);

public sealed record ConnectionLinkResponse(string Link);

public sealed record AdministrationUserDto(
    Guid Id,
    string DisplayName,
    IReadOnlyList<Guid> RoleIds,
    ChannelPermission Permissions = ChannelPermission.None,
    bool IsCreator = false);

public sealed record AdministrationAuditDto(
    Guid Id,
    Guid ActorId,
    string Action,
    Guid? TargetId,
    DateTimeOffset CreatedAt,
    string? ActorName = null,
    string? TargetName = null,
    string? RelatedName = null)
{
    /// <summary>Safe field values recorded at the time of an edit, when available.</summary>
    public IReadOnlyList<AdministrationAuditChangeDto>? Changes { get; init; }
}

/// <summary>Describes one change to the channel name, category, position or icon.</summary>
public sealed record AdministrationAuditChangeDto(string Field, string? Before, string? After);

public sealed record AdministrationSnapshotDto(
    IReadOnlyList<ManagedChannelDto> Channels,
    IReadOnlyList<AdministrationUserDto> Users,
    IReadOnlyList<ChannelRoleOverwriteDto> Overwrites,
    IReadOnlyList<AdministrationAuditDto> Audit,
    Guid? StartTextChannelId = null);

/// <summary>Blocks a participant together with all recorded network and hardware evidence.</summary>
public sealed record CreateBanRequest(Guid RequestId, Guid UserId, DateTimeOffset? ExpiresAt, string? Reason = null)
{
    /// <summary>Requires a participant and bounds the optional reason.</summary>
    public void Validate()
    {
        if (RequestId == Guid.Empty)
            throw new ArgumentException("RequestId is required.", nameof(RequestId));
        if (Reason is { Length: > 512 }) throw new ArgumentException("The ban reason is too long.", nameof(Reason));
        if (UserId == Guid.Empty)
            throw new ArgumentException("The profile identifier is invalid.", nameof(UserId));
    }
}

public sealed record ProfileDeviceDto(
    Guid Id,
    HardwarePlatform Platform,
    DateTimeOffset FirstSeenAt,
    DateTimeOffset LastSeenAt,
    IReadOnlyList<HardwareComponentDto> Components,
    bool IsBlocked,
    bool IsConnected = false);

public sealed record BannedDeviceDto(Guid Id, Guid? ProfileDeviceId, HardwareFingerprintDto HardwareFingerprint);

/// <summary>Safe administrative representation of a ban rule.</summary>
public sealed record BanDto(
    Guid Id,
    Guid? UserId,
    string? IpAddress,
    IReadOnlyList<BannedDeviceDto> Devices,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? RevokedAt,
    bool IsActive,
    int IpAddressCount = 0,
    string? DisplayName = null,
    string? Reason = null);

/// <summary>Idempotent command used to revoke a ban rule.</summary>
public sealed record RevokeBanRequest(Guid RequestId);
