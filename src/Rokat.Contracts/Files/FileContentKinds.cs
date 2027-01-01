namespace Rokat.Contracts.Files;

/// <summary>Classifies attachment candidates consistently across HTTP and desktop views.</summary>
public static class FileContentKinds
{
    public const int CollapsedLines = 10;
    public const int ExpandedLines = 200;
    public const int MaximumExcerptCharacters = 64 * 1024;

    public static bool IsText(string name) => Extension(name) is
        ".txt" or ".log" or ".json" or ".yaml" or ".yml" or ".md" or ".xml";

    public static bool IsArchive(string name) => Extension(name) is ".zip" or ".7z" or ".rar";
    public static bool HasContent(string name) => IsText(name) || IsArchive(name);

    public static bool IsAudio(string name, string? contentType = null) =>
        contentType?.StartsWith("audio/", StringComparison.OrdinalIgnoreCase) == true ||
        Extension(name) is ".mp3" or ".flac" or ".wav" or ".ogg" or ".opus" or ".m4a" or ".aac" or ".aif" or ".aiff"
            or ".wma";

    /// <summary>Identifies an image candidate by its media type or the final extension of its display name.</summary>
    public static bool IsImage(string name, string? contentType = null) =>
        contentType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true ||
        Extension(name) is ".png" or ".jpg" or ".jpeg" or ".webp" or ".gif" or ".bmp";

    /// <summary>Identifies a video candidate without assuming that a decoder can open its contents.</summary>
    public static bool IsVideo(string name, string? contentType = null) =>
        contentType?.StartsWith("video/", StringComparison.OrdinalIgnoreCase) == true ||
        Extension(name) is ".mp4" or ".m4v" or ".mkv" or ".webm" or ".mov" or ".avi" or ".ogv" or ".mpeg" or ".mpg"
            or ".ts";

    /// <summary>Uses the same audio-first classification as the attachment viewer when offering thumbnails.</summary>
    public static bool CanUseAsThumbnail(string name, string? contentType) =>
        !IsAudio(name, contentType) && (IsImage(name, contentType) || IsVideo(name, contentType));

    private static string Extension(string name) => Path.GetExtension(name).ToLowerInvariant();
}
