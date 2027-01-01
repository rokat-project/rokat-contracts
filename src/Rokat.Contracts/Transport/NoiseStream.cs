using System.Buffers;
using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Rokat.Contracts.Transport;

/// <summary>Authenticates complete, bounded records before exposing any bytes to HTTP. Owns the underlying stream.</summary>
internal sealed class NoiseStream(Stream inner, NoiseChannel channel) : Stream
{
    private const int MaximumRecord = NoiseChannel.BlockSize + NoiseChannel.TagSize;
    private readonly SemaphoreSlim _reader = new(1, 1);
    private readonly SemaphoreSlim _writer = new(1, 1);
    private readonly byte[] _readBuffer = new byte[MaximumRecord];
    private int _position;
    private int _remaining;
    private int _closed;
    private bool _end;

    public override bool CanRead => _closed == 0;
    public override bool CanWrite => _closed == 0;
    public override bool CanSeek => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Flush() => inner.Flush();
    public override Task FlushAsync(CancellationToken cancellationToken) => inner.FlushAsync(cancellationToken);

    public override int Read(byte[] buffer, int offset, int count) =>
        ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        await _reader.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_closed != 0, this);
            if (_end) return 0;
            if (_remaining == 0)
            {
                await inner.ReadExactlyAsync(_readBuffer.AsMemory(0, 2), cancellationToken).ConfigureAwait(false);
                var size = BinaryPrimitives.ReadUInt16BigEndian(_readBuffer);
                if (size is < NoiseChannel.TagSize or > MaximumRecord)
                    throw new IOException("Invalid Noise frame.");
                await inner.ReadExactlyAsync(_readBuffer.AsMemory(0, size), cancellationToken).ConfigureAwait(false);
                _position = 0;
                _remaining = channel.Open(_readBuffer.AsSpan(0, size));
                _end = _remaining == 0;
            }

            var count = Math.Min(buffer.Length, _remaining);
            var source = _readBuffer.AsSpan(_position, count);
            source.CopyTo(buffer.Span);
            CryptographicOperations.ZeroMemory(source);
            _remaining -= count;
            _position += count;
            return count;
        }
        catch
        {
            Abort();
            throw;
        }
        finally
        {
            if (_closed != 0) CryptographicOperations.ZeroMemory(_readBuffer);
            _reader.Release();
        }
    }

    public override void Write(byte[] buffer, int offset, int count) =>
        WriteAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();

    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        await _writer.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_closed != 0, this);
            if (buffer.IsEmpty) return;
            var frame = ArrayPool<byte>.Shared.Rent(Math.Min(buffer.Length, NoiseChannel.BlockSize) +
                NoiseChannel.TagSize + 2);
            try
            {
                while (!buffer.IsEmpty)
                {
                    var count = Math.Min(buffer.Length, NoiseChannel.BlockSize);
                    await WriteFrameAsync(buffer[..count], frame, cancellationToken).ConfigureAwait(false);
                    buffer = buffer[count..];
                }
            }
            finally { ArrayPool<byte>.Shared.Return(frame); }
        }
        catch
        {
            Abort();
            throw;
        }
        finally { _writer.Release(); }
    }

    private ValueTask WriteFrameAsync(ReadOnlyMemory<byte> data, byte[] frame, CancellationToken token)
    {
        var size = data.Length + NoiseChannel.TagSize;
        BinaryPrimitives.WriteUInt16BigEndian(frame, (ushort)size);
        channel.Seal(data.Span, frame.AsSpan(2, size));
        return inner.WriteAsync(frame.AsMemory(0, size + 2), token);
    }

    private void Abort()
    {
        if (Interlocked.Exchange(ref _closed, 1) == 0) Release();
    }

    private void Release()
    {
        channel.Dispose();
        if (_reader.Wait(0))
        {
            CryptographicOperations.ZeroMemory(_readBuffer);
            _reader.Release();
        }
        inner.Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) CloseAsync().AsTask().GetAwaiter().GetResult();
        base.Dispose(disposing);
    }

    public override async ValueTask DisposeAsync()
    {
        await CloseAsync().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    private async ValueTask CloseAsync()
    {
        if (Interlocked.Exchange(ref _closed, 1) != 0) return;
        try
        {
            if (!_writer.Wait(0)) return;
            try
            {
                using var deadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(250));
                await WriteFrameAsync(ReadOnlyMemory<byte>.Empty, new byte[2 + NoiseChannel.TagSize], deadline.Token)
                    .ConfigureAwait(false);
                await inner.FlushAsync(deadline.Token).ConfigureAwait(false);
            }
            catch (Exception e) when (e is OperationCanceledException or IOException or ObjectDisposedException) { }
            finally { _writer.Release(); }
        }
        finally { Release(); }
    }
}
