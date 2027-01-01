namespace Rokat.Contracts.Channels;

/// <summary>Contains role definitions and overwrite versions available to a channel access manager.</summary>
public sealed record ChannelAccessResponse(
    Guid ChannelId,
    IReadOnlyList<RoleDto> Roles,
    IReadOnlyList<ChannelRoleOverwriteDto> Overwrites);

/// <summary>Identifies a local profile available for role assignment.</summary>
public sealed record RoleAssignmentUserDto(Guid UserId, string DisplayName);

/// <summary>Describes an ordered named role and its server permission mask.</summary>
public sealed record RoleDto(
    Guid Id,
    string Name,
    ChannelPermission Permissions,
    long Version,
    int Position,
    string? Color = null);

/// <summary>Requests creating a role.</summary>
public sealed record CreateRoleRequest(
    Guid RequestId,
    string Name,
    ChannelPermission Permissions,
    int Position = 0,
    string? Color = null);

/// <summary>Requests changing a role definition with optimistic version checking.</summary>
public sealed record UpdateRoleRequest(
    Guid RequestId,
    Guid RoleId,
    string Name,
    ChannelPermission Permissions,
    long ExpectedVersion,
    int Position = 0,
    string? Color = null);

public sealed record DeleteRoleRequest(Guid RequestId, Guid RoleId, long ExpectedVersion);

/// <summary>Associates one profile with one role.</summary>
public sealed record RoleAssignmentDto(Guid UserId, Guid RoleId, long Version);

/// <summary>Requests assigning or removing an ordinary role.</summary>
public sealed record SetRoleAssignmentRequest(
    Guid RequestId,
    Guid UserId,
    Guid RoleId,
    bool Assigned,
    long ExpectedVersion = 0);

/// <summary>Stores one channel-specific allow/deny overwrite for a role.</summary>
public sealed record ChannelRoleOverwriteDto(
    Guid ChannelId,
    Guid RoleId,
    ChannelPermission Allow,
    ChannelPermission Deny,
    long Version);

/// <summary>Requests creating or changing a channel role overwrite.</summary>
public sealed record UpsertChannelRoleOverwriteRequest(
    Guid RequestId,
    Guid ChannelId,
    Guid RoleId,
    ChannelPermission Allow,
    ChannelPermission Deny,
    long ExpectedVersion = 0);

/// <summary>Requests removing a channel role overwrite.</summary>
public sealed record DeleteChannelRoleOverwriteRequest(
    Guid RequestId,
    Guid ChannelId,
    Guid RoleId,
    long ExpectedVersion = 0);
