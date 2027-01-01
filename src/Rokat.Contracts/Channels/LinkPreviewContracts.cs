namespace Rokat.Contracts.Channels;

/// <summary>Defines bounded metadata and image sizes shared by link preview producers and consumers.</summary>
public static class LinkPreviewLimits
{
    public const int MaximumPreviews = 1;
    public const int MaximumUrlLength = 4096;
    public const int MaximumSiteNameLength = 100;
    public const int MaximumTitleLength = 300;
    public const int MaximumDescriptionLength = 1000;
    public const int MaximumImageBytes = 2 * 1024 * 1024;
}

public sealed record LinkPreviewDto(
    string Url,
    string? SiteName,
    string? Title,
    string? Description,
    bool HasImage);

public sealed record MessageLinkPreviewsResponse(IReadOnlyList<LinkPreviewDto> Previews);
