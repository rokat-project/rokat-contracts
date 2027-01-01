namespace Rokat.Contracts.Files;

/// <summary>Bounds image derivatives consistently across server generation, transport and client decoding.</summary>
public static class FilePreviewLimits
{
    public const int MaximumBytes = 4 * 1024 * 1024;
    public const int MaximumDimension = 1600;
    public const long MaximumSourcePixels = 64_000_000;
    public const int MaximumAnimationBytes = 32 * 1024 * 1024;
    public const int DirectAnimationBytes = 8 * 1024 * 1024;
    public const int DirectAnimationWidth = 2560;
    public const int DirectAnimationHeight = 1440;
    public const int AnimationWidth = 1280;
    public const int AnimationHeight = 720;
    public const int MaximumAnimationFrames = 10_000;
    public const int MaximumAnimationFramesPerSecond = 30;
}
