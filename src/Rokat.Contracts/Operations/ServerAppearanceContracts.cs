using Rokat.Contracts.Security;

namespace Rokat.Contracts.Operations;

public sealed record ServerAppearanceDto(
    long Version,
    string LightAccentColor,
    string DarkAccentColor,
    string? Description,
    string? Rules = null,
    string? BannerUrl = null,
    ProfileCropDto? BannerCrop = null,
    string? CoverUrl = null,
    ProfileCropDto? CoverCrop = null,
    string? CoverColor = null);

public sealed record ServerAppearancePublishRequest(
    Guid RequestId,
    long ExpectedVersion,
    string LightAccentColor,
    string DarkAccentColor,
    string? Description,
    string? Rules = null,
    byte[]? BannerContent = null,
    bool RemoveBanner = false,
    ProfileCropDto? BannerCrop = null,
    byte[]? CoverContent = null,
    bool RemoveCover = false,
    ProfileCropDto? CoverCrop = null,
    string? CoverColor = null);

public sealed record ServerBannerSourceDto(long Version, byte[] Content, ProfileCropDto Crop);

public sealed record ServerCoverSourceDto(long Version, byte[] Content, ProfileCropDto Crop);

/// <summary>Validates normalized server image framing and maps it to a square source region.</summary>
public static class ServerBannerCropPolicy
{
    public static bool IsValid(ProfileCropDto crop) => double.IsFinite(crop.X) && crop.X is >= 0 and <= 1 &&
                                                       double.IsFinite(crop.Y) && crop.Y is >= 0 and <= 1 &&
                                                       double.IsFinite(crop.Scale) && crop.Scale is >= 1 and <= 8;

    public static (double X, double Y, double Size) SourceRegion(int width, int height, ProfileCropDto crop)
    {
        if (width <= 0 || height <= 0 || !IsValid(crop)) throw new ArgumentOutOfRangeException(nameof(crop));
        var size = Math.Min(width, height) / crop.Scale;
        return ((width - size) * crop.X, (height - size) * crop.Y, size);
    }
}

/// <summary>Bounds the public server name, appearance text, and artwork.</summary>
public static class ServerAppearanceLimits
{
    public const int NameLength = 48;
    public const int DescriptionLength = 1024;
    public const int RulesLength = 4096;
    public const int BannerUploadBytes = 8 * 1024 * 1024;
    public const int BannerStoredBytes = 2 * 1024 * 1024;
    public const int BannerWidth = 1024;
    public const int BannerHeight = 1024;
    public const int CoverUploadBytes = ProfileConstants.MaximumBannerUploadBytes;
    public const int CoverWidth = ProfileConstants.MaximumBannerWidth;
    public const int CoverHeight = ProfileConstants.MaximumBannerHeight;
}
