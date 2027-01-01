using Rokat.Contracts.Realtime;

namespace Rokat.Contracts.Security;

/// <summary>One role rendered in the server-wide member directory.</summary>
public sealed record MemberRoleDto(Guid Id, string Name, int Position, string? Color = null);

/// <summary>One profile rendered in the server-wide member directory.</summary>
public sealed record MemberCardDto(
    Guid UserId,
    string DisplayName,
    string? AvatarUrl,
    bool IsOnline,
    IReadOnlyList<MemberRoleDto> Roles,
    string? ActivityText = null,
    long AvatarVersion = 0,
    long BannerVersion = 0,
    string? BannerUrl = null,
    string? AboutMe = null,
    string? CustomStatus = null,
    string? AccentColor = null,
    IReadOnlyList<ProfileLinkDto>? Links = null,
    ProfileCropDto? AvatarCrop = null,
    ProfileCropDto? BannerCrop = null,
    DateTimeOffset? JoinedAt = null,
    DateTimeOffset? LastSeenAt = null,
    long ProfileVersion = 0,
    GameActivityDto? GameActivity = null,
    PresenceStatus Presence = PresenceStatus.Offline,
    bool IsBot = false);

/// <summary>A sorted role bucket in the server-wide member directory.</summary>
public sealed record MemberGroupDto(Guid? RoleId, string? RoleName, int Position, IReadOnlyList<MemberCardDto> Members);

/// <summary>Snapshot of all profiles visible to the authenticated user.</summary>
public sealed record MemberDirectoryResponse(long Version, IReadOnlyList<MemberGroupDto> Groups);
