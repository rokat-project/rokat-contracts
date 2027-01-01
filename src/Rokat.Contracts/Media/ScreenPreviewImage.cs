namespace Rokat.Contracts.Media;

/// <summary>Defines the JPEG envelope accepted by both the room gateway and the screen preview decoder.</summary>
public static class ScreenPreviewImage
{
    public const int Width = 320;
    public const int Height = 180;
    public const int MaximumBytes = 32_768;

    /// <summary>Checks size, baseline markers and scan boundaries without invoking a native decoder.</summary>
    // Accept only a single baseline RGB/YUV scan. Reject application metadata,
    // unexpected dimensions, trailing bytes and truncated marker segments before
    // passing untrusted data to the native decoder.
    public static bool IsValid(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length is < 4 or > MaximumBytes || bytes[0] != 0xff || bytes[1] != 0xd8)
            return false;

        var position = 2;
        var frame = false;
        while (position < bytes.Length)
        {
            if (bytes[position++] != 0xff) return false;
            while (position < bytes.Length && bytes[position] == 0xff) position++;
            if (position >= bytes.Length) return false;
            var marker = bytes[position++];
            if (marker is not (0xe0 or 0xc0 or 0xc4 or 0xdb or 0xdd or 0xda) ||
                position + 2 > bytes.Length) return false;
            var length = (bytes[position] << 8) | bytes[position + 1];
            if (length < 2 || length > bytes.Length - position) return false;
            var segment = bytes.Slice(position + 2, length - 2);
            position += length;

            switch (marker)
            {
                case 0xe0:
                    // JFIF without an embedded thumbnail.
                    if (segment.Length != 14 || !segment[..5].SequenceEqual("JFIF\0"u8) ||
                        segment[12] != 0 || segment[13] != 0) return false;
                    break;
                case 0xc0:
                    if (frame || segment.Length != 15 || segment[0] != 8 ||
                        ((segment[1] << 8) | segment[2]) != Height ||
                        ((segment[3] << 8) | segment[4]) != Width || segment[5] != 3) return false;
                    frame = true;
                    break;
                case 0xdd:
                    if (segment.Length != 2) return false;
                    break;
                case 0xda:
                    if (!frame || segment.Length != 10 || segment[0] != 3) return false;
                    var hasData = false;
                    while (position < bytes.Length)
                    {
                        var value = bytes[position++];
                        if (value != 0xff)
                        {
                            hasData = true;
                            continue;
                        }

                        if (position >= bytes.Length) return false;
                        var next = bytes[position++];
                        if (next == 0x00)
                        {
                            hasData = true;
                            continue;
                        }
                        if (next is >= 0xd0 and <= 0xd7) continue;
                        return next == 0xd9 && hasData && position == bytes.Length;
                    }
                    return false;
            }
        }

        return false;
    }
}
