using System.Buffers.Binary;

namespace Rokat.Contracts.Channels;

public enum ServerEmojiGifFailure
{
    None,
    FileSize,
    Dimensions,
    Invalid,
    Complexity
}

public readonly record struct ServerEmojiGifInspection(ServerEmojiGifFailure Failure, int Width, int Height,
    int FrameCount, long WorkUnits);

/// <summary>Bounds GIF structure and estimated decode work without allocating a native codec or frame metadata.</summary>
public static class ServerEmojiGifBudget
{
    public static bool IsGif(ReadOnlySpan<byte> data) =>
        data.StartsWith("GIF87a"u8) || data.StartsWith("GIF89a"u8);

    /// <summary>
    /// Inspects the GIF data stream. The native decoder must still verify its dimensions, frame count and pixels.
    /// The work estimate includes the full logical canvas for each frame (even a small delta), a per-frame
    /// metadata/setup charge, and an extra canvas for RestorePrevious. It is not a memory measurement or a timeout.
    /// </summary>
    public static ServerEmojiGifInspection Inspect(ReadOnlySpan<byte> data, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (data.Length is <= 0 or > ServerEmojiLimits.MaximumUploadBytes)
            return new(ServerEmojiGifFailure.FileSize, 0, 0, 0, 0);
        if (data.Length < 13 || !IsGif(data))
            return new(ServerEmojiGifFailure.Invalid, 0, 0, 0, 0);

        var width = BinaryPrimitives.ReadUInt16LittleEndian(data[6..]);
        var height = BinaryPrimitives.ReadUInt16LittleEndian(data[8..]);
        if (width is 0 or > ServerEmojiLimits.MaximumDimension || height is 0 or > ServerEmojiLimits.MaximumDimension)
            return new(ServerEmojiGifFailure.Dimensions, width, height, 0, 0);

        var offset = 13;
        var frames = 0;
        var work = 0L;
        var canvasPixels = (long)width * height;
        var restorePrevious = false;
        if (!SkipColorTable(data, ref offset, data[10]))
            return new(ServerEmojiGifFailure.Invalid, width, height, frames, work);

        while (offset < data.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();
            switch (data[offset++])
            {
                case 0x3B: // Trailer. Bytes following the first complete data stream are not frames.
                    return new(frames > 0 ? ServerEmojiGifFailure.None : ServerEmojiGifFailure.Invalid,
                        width, height, frames, work);
                case 0x21: // Extension.
                    if (offset >= data.Length)
                        return new(ServerEmojiGifFailure.Invalid, width, height, frames, work);
                    var extension = data[offset++];
                    if (extension == 0xF9)
                    {
                        // Graphic Control Extension: size, four data bytes, terminator.
                        if (data.Length - offset < 6 || data[offset] != 4 || data[offset + 5] != 0)
                            return new(ServerEmojiGifFailure.Invalid, width, height, frames, work);

                        // Undefined disposal values are charged conservatively too.
                        restorePrevious = ((data[offset + 1] >> 2) & 7) >= 3;
                        offset += 6;
                    }
                    else if (!SkipSubBlocks(data, ref offset, cancellationToken, out _))
                        return new(ServerEmojiGifFailure.Invalid, width, height, frames, work);
                    break;
                case 0x2C: // Image Descriptor.
                    if (data.Length - offset < 9)
                        return new(ServerEmojiGifFailure.Invalid, width, height, frames, work);
                    var left = BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]);
                    var top = BinaryPrimitives.ReadUInt16LittleEndian(data[(offset + 2)..]);
                    var frameWidth = BinaryPrimitives.ReadUInt16LittleEndian(data[(offset + 4)..]);
                    var frameHeight = BinaryPrimitives.ReadUInt16LittleEndian(data[(offset + 6)..]);
                    var packed = data[offset + 8];
                    offset += 9;

                    if (frameWidth == 0 || frameHeight == 0 || left + frameWidth > width || top + frameHeight > height)
                        return new(ServerEmojiGifFailure.Invalid, width, height, frames, work);

                    frames++;
                    work += canvasPixels + ServerEmojiLimits.GifFrameMetadataWorkUnits +
                            (restorePrevious ? canvasPixels : 0);
                    if (work > ServerEmojiLimits.MaximumGifWorkUnits)
                        return new(ServerEmojiGifFailure.Complexity, width, height, frames, work);

                    restorePrevious = false;
                    if (!SkipColorTable(data, ref offset, packed) || offset >= data.Length ||
                        data[offset++] is < 2 or > 8 ||
                        !SkipSubBlocks(data, ref offset, cancellationToken, out var hasImageData) || !hasImageData)
                        return new(ServerEmojiGifFailure.Invalid, width, height, frames, work);
                    break;
                default:
                    return new(ServerEmojiGifFailure.Invalid, width, height, frames, work);
            }
        }

        return new(ServerEmojiGifFailure.Invalid, width, height, frames, work);
    }

    private static bool SkipColorTable(ReadOnlySpan<byte> data, ref int offset, byte packed)
    {
        if ((packed & 0x80) == 0) return true;
        var length = 3 << ((packed & 7) + 1);
        if (length > data.Length - offset) return false;
        offset += length;
        return true;
    }

    private static bool SkipSubBlocks(ReadOnlySpan<byte> data, ref int offset, CancellationToken cancellationToken,
        out bool hasData)
    {
        hasData = false;
        while (offset < data.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var length = data[offset++];
            if (length == 0) return true;
            if (length > data.Length - offset) return false;
            offset += length;
            hasData = true;
        }

        return false;
    }
}

