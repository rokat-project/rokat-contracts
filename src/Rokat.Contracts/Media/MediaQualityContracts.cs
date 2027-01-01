namespace Rokat.Contracts.Media;

public enum ScreenSharePreset
{
    P480p30,
    P720p30,
    P1080p30,
    P1080p60,
    P1440p60,
    P4K60
}

public sealed record ScreenShareQualityDto(int Width, int Height, int FramesPerSecond, int BitrateKbps);

public sealed record ScreenSharePresetDto(ScreenSharePreset Preset, string Name, ScreenShareQualityDto Quality);

public sealed record ServerMediaQualityDto(
    ScreenSharePreset MaximumScreenSharePreset,
    int MaximumMicrophoneBitrateKbps,
    long Version);

public sealed record UpdateServerMediaQualityRequest(
    Guid RequestId,
    ScreenSharePreset MaximumScreenSharePreset,
    int MaximumMicrophoneBitrateKbps,
    long ExpectedVersion);

public sealed record AuthorizeScreenShareRequest(Guid RequestId, ScreenShareQualityDto Quality);

public sealed record StopScreenShareRequest(Guid RequestId);

/// <summary>Ограничивает параметры микрофона и демонстрации экрана выбранным серверным пресетом.</summary>
public static class MediaQualityPolicy
{
    public const int DefaultMicrophoneBitrateKbps = 64;

    public static IReadOnlyList<int> MicrophoneBitratesKbps { get; } =
        Array.AsReadOnly([32, 64, 96, 128, 192, 256]);

    public static IReadOnlyList<ScreenSharePresetDto> ScreenSharePresets { get; } = Array.AsReadOnly([
        new ScreenSharePresetDto(ScreenSharePreset.P480p30, "480p/30", new ScreenShareQualityDto(854, 480, 30, 2_000)),
        new ScreenSharePresetDto(ScreenSharePreset.P720p30, "720p/30", new ScreenShareQualityDto(1280, 720, 30, 4_000)),
        new ScreenSharePresetDto(ScreenSharePreset.P1080p30, "1080p/30", new ScreenShareQualityDto(1920, 1080, 30, 6_000)),
        new ScreenSharePresetDto(ScreenSharePreset.P1080p60, "1080p/60", new ScreenShareQualityDto(1920, 1080, 60, 10_000)),
        new ScreenSharePresetDto(ScreenSharePreset.P1440p60, "1440p/60", new ScreenShareQualityDto(2560, 1440, 60, 16_000)),
        new ScreenSharePresetDto(ScreenSharePreset.P4K60, "4K/60", new ScreenShareQualityDto(3840, 2160, 60, 25_000))
    ]);

    private static readonly ScreenShareQualityDto[] BitrateProfiles =
    [
        .. ScreenSharePresets
            .Select(preset => preset.Quality)
            .Concat([
                new ScreenShareQualityDto(1280, 720, 60, 6_000),
                new ScreenShareQualityDto(2560, 1440, 30, 12_000),
                new ScreenShareQualityDto(3840, 2160, 30, 20_000)
            ])
            .OrderBy(profile => profile.BitrateKbps)
    ];

    public static ScreenSharePresetDto GetPreset(ScreenSharePreset preset) =>
        ScreenSharePresets.FirstOrDefault(x => x.Preset == preset) ??
        throw new ArgumentOutOfRangeException(nameof(preset));

    public static bool IsValid(ScreenShareQualityDto? quality) => quality is
    {
        Width: > 0 and <= 3840,
        Height: > 0 and <= 2160, FramesPerSecond: > 0 and <= 60, BitrateKbps: > 0 and <= 25_000
    };

    public static bool IsWithin(ScreenShareQualityDto? quality, ScreenSharePreset maximum) => IsValid(quality) &&
        ScreenSharePresets.FirstOrDefault(x => x.Preset == maximum) is { } ceiling &&
        quality!.Width <= ceiling.Quality.Width && quality.Height <= ceiling.Quality.Height &&
        quality.FramesPerSecond <= ceiling.Quality.FramesPerSecond &&
        quality.BitrateKbps <= ceiling.Quality.BitrateKbps;

    public static bool IsMicrophoneBitrate(int bitrateKbps) => MicrophoneBitratesKbps.Contains(bitrateKbps);

    /// <summary>Fits native source pixels into the server ceiling, retaining aspect ratio without upscaling.</summary>
    public static ScreenShareQualityDto SourceQuality(int width, int height, ScreenSharePreset maximum)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        var ceiling = GetPreset(maximum).Quality;
        var scale = Math.Min(1d, Math.Min((double)ceiling.Width / width, (double)ceiling.Height / height));
        var fittedWidth = Math.Max(1, (int)Math.Floor(width * scale));
        var fittedHeight = Math.Max(1, (int)Math.Floor(height * scale));
        if (fittedWidth > 1) fittedWidth &= ~1;
        if (fittedHeight > 1) fittedHeight &= ~1;
        var bitrate = BitrateProfiles.FirstOrDefault(profile =>
                              profile.Width >= fittedWidth &&
                              profile.Height >= fittedHeight && profile.FramesPerSecond >= ceiling.FramesPerSecond)
                          ?.BitrateKbps
                      ?? ceiling.BitrateKbps;
        return new ScreenShareQualityDto(fittedWidth, fittedHeight, ceiling.FramesPerSecond, Math.Min(bitrate, ceiling.BitrateKbps));
    }

    public static int EffectiveMicrophoneBitrate(int requestedKbps, int maximumKbps) =>
        MicrophoneBitratesKbps.Last(x => x <= Math.Min(requestedKbps, maximumKbps));
}
