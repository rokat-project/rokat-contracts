using System.Buffers;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Rokat.Contracts.Media;

/// <summary>Bounds each optional preview write and keeps at most one ordered assembly per room socket.</summary>
public sealed class ScreenPreviewFragments
{
    public const int ControlLimit = 4096;
    public const int FrameLimit = 49_152;
    private const int PartBytes = 2880;
    private Guid _id;
    private byte[]? _buffer;
    private int _length;
    private long _started;

    /// <summary>Spaces consecutive writes so a snapshot cannot fill the transport queue in a single burst.</summary>
    public static async IAsyncEnumerable<byte[]> SplitPacedAsync(byte[] frame,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var first = true;
        foreach (var part in Split(frame))
        {
            if (!first) await Task.Delay(TimeSpan.FromMilliseconds(20), cancellationToken).ConfigureAwait(false);
            first = false;
            yield return part;
        }
    }

    /// <summary>Yields standalone JSON messages so a control or an ICE restart can run between writes.</summary>
    public static IEnumerable<byte[]> Split(byte[] frame)
    {
        if (frame.Length <= ControlLimit)
        {
            yield return frame;
            yield break;
        }
        if (frame.Length > FrameLimit) yield break;
        var id = Guid.NewGuid();
        var output = new ArrayBufferWriter<byte>(ControlLimit);
        using var writer = new Utf8JsonWriter(output);
        for (var offset = 0; offset < frame.Length; offset += PartBytes)
        {
            output.ResetWrittenCount();
            writer.Reset(output);
            writer.WriteStartObject();
            writer.WriteString("type", "screen-preview-part");
            writer.WriteString("id", id);
            writer.WriteNumber("offset", offset);
            writer.WriteNumber("total", frame.Length);
            writer.WriteBase64String("data", frame.AsSpan(offset, Math.Min(PartBytes, frame.Length - offset)));
            writer.WriteEndObject();
            writer.Flush();
            yield return output.WrittenSpan.ToArray();
        }
    }

    /// <summary>Accepts one part on the single socket reader. Returns only a complete preview frame.</summary>
    public byte[]? Accept(ReadOnlyMemory<byte> message)
    {
        if (message.Length > ControlLimit) return null;
        try
        {
            using var json = JsonDocument.Parse(message);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("type", out var kind) || kind.ValueKind != JsonValueKind.String ||
                !kind.ValueEquals("screen-preview-part") ||
                !root.TryGetProperty("id", out var key) || key.ValueKind != JsonValueKind.String ||
                !key.TryGetGuid(out var id) || id == Guid.Empty ||
                !root.TryGetProperty("offset", out var start) || start.ValueKind != JsonValueKind.Number ||
                !start.TryGetInt32(out var offset) || offset < 0 ||
                !root.TryGetProperty("total", out var size) || size.ValueKind != JsonValueKind.Number ||
                !size.TryGetInt32(out var total) || total is <= ControlLimit or > FrameLimit || offset >= total ||
                !root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.String ||
                !data.TryGetBytesFromBase64(out var part) || part.Length != Math.Min(PartBytes, total - offset))
                return null;
            if (offset == 0)
            {
                _buffer = new byte[total];
                _id = id;
                _length = 0;
                _started = Stopwatch.GetTimestamp();
            }
            if (_buffer?.Length != total || _id != id || _length != offset ||
                Stopwatch.GetElapsedTime(_started) >= TimeSpan.FromSeconds(3)) return null;

            part.CopyTo(_buffer, offset);
            _length += part.Length;
            if (_length < total) return null;
            var frame = _buffer;
            _buffer = null;
            using var payload = JsonDocument.Parse(frame);
            return payload.RootElement.ValueKind == JsonValueKind.Object &&
                   payload.RootElement.TryGetProperty("type", out var type) &&
                   type.ValueKind == JsonValueKind.String && type.ValueEquals("screen-preview-frame")
                ? frame : null;
        }
        catch (JsonException) { return null; }
    }
}
