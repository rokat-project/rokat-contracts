using Rokat.Contracts.Realtime;

namespace Rokat.Contracts.Security;

public sealed record ProfileDto(
    Guid UserId,
    string DisplayName,
    long AvatarVersion,
    bool HasAvatar,
    bool IsOnline,
    long BannerVersion = 0,
    bool HasBanner = false,
    string? AboutMe = null,
    string? CustomStatus = null,
    string? AccentColor = null,
    IReadOnlyList<ProfileLinkDto>? Links = null,
    ProfileCropDto? AvatarCrop = null,
    ProfileCropDto? BannerCrop = null,
    DateTimeOffset? JoinedAt = null,
    DateTimeOffset? LastSeenAt = null,
    long ProfileVersion = 0,
    PresenceStatus Presence = PresenceStatus.Offline,
    PresenceStatus SelectedPresence = PresenceStatus.Online,
    bool IsBot = false,
    long? DecorationExpiredVersion = null);

public sealed record ProfileLinkDto(string Label, string Url);

public sealed record ProfileCropDto(double X = .5, double Y = .5, double Scale = 1);

public sealed record GameActivityDto(
    string GameId,
    string Name,
    DateTimeOffset? StartedAt = null,
    string? Details = null,
    string? State = null);

public sealed record UpdateGameActivityRequest(Guid RequestId, GameActivityDto? Activity);

public sealed record GameActivityChanged(Guid UserId, GameActivityDto? Activity, long Version);

public sealed record DeleteProfileRequest(Guid RequestId, Guid InstanceId, string ProfileSecret);

public sealed record ProfileChanged(Guid UserId, long AvatarVersion, long ProfileVersion = 0, long BannerVersion = 0);

public sealed record MemberPresenceChanged(long Version);

/// <summary>Defines the bounded image upload and presentation contract shared by server and desktop.</summary>
public static class AvatarConstants
{
    public const int MaximumUploadBytes = 3 * 1024 * 1024;
    public const int MaximumDimension = 512;
}

/// <summary>Bounds profile media and text independently of desktop validation.</summary>
public static class ProfileConstants
{
    public const int MaximumBannerUploadBytes = 8 * 1024 * 1024;
    public const int MaximumBannerWidth = 1536;
    public const int MaximumBannerHeight = 512;
    public const long MaximumDecodedFrameBytes = 256L * 1024 * 1024;
    public const int MaximumAboutMeLength = 300;
    public const int MaximumStatusLength = 80;
    public const int MaximumLinks = 5;
    public const int MaximumLinkLabelLength = 64;
    public const int MaximumLinkUrlLength = 1400;
    public const int MaximumLinksJsonLength = 8192;
}
