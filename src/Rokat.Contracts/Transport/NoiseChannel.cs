using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Rokat.Contracts.Transport;

/// <summary>Owns a single native NX handshake and the two independent directional cipher states.</summary>
internal sealed partial class NoiseChannel : SafeHandleZeroOrMinusOneIsInvalid
{
    private const string Library = "Rokat.Native.Noise";
    internal const int HelloSize = 32;
    internal const int ReplySize = 96;
    internal const int BindingSize = 64;
    internal const int BlockSize = 16 * 1024;
    internal const int TagSize = 16;

    private NoiseChannel(nint value) : base(true)
    {
        SetHandle(value);
        if (IsInvalid) throw new IOException("Noise handshake failed.");
    }

    internal static unsafe NoiseChannel Begin(Span<byte> hello)
    {
        if (hello.Length != HelloSize) throw new ArgumentException(nameof(hello));
        fixed (byte* buffer = hello) return new NoiseChannel(BeginNative(buffer));
    }

    internal unsafe void Finish(ReadOnlySpan<byte> reply, Span<byte> binding)
    {
        if (reply.Length != ReplySize || binding.Length != BindingSize) throw new IOException("Invalid Noise reply.");
        fixed (byte* message = reply, context = binding)
            if (FinishNative(this, message, context) != 0) throw new IOException("Noise handshake failed.");
    }

    internal static unsafe NoiseChannel Accept(ReadOnlySpan<byte> privateKey, ReadOnlySpan<byte> hello,
        Span<byte> reply, Span<byte> binding)
    {
        if (privateKey.Length != 32 || hello.Length != HelloSize || reply.Length != ReplySize ||
            binding.Length != BindingSize) throw new IOException("Invalid Noise handshake.");
        fixed (byte* secret = privateKey, message = hello, response = reply, context = binding)
            return new NoiseChannel(AcceptNative(secret, message, response, context));
    }

    internal unsafe void Seal(ReadOnlySpan<byte> data, Span<byte> destination)
    {
        if (data.Length > BlockSize || destination.Length < data.Length + TagSize)
            throw new IOException("Invalid Noise record size.");
        fixed (byte* input = data, output = destination)
            if (SealNative(this, input, data.Length, output, destination.Length) != data.Length + TagSize)
                throw new IOException("Noise record encryption failed.");
    }

    internal unsafe int Open(Span<byte> data)
    {
        if (data.Length is < TagSize or > BlockSize + TagSize) throw new IOException("Invalid Noise record size.");
        fixed (byte* buffer = data)
        {
            var size = OpenNative(this, buffer, data.Length, buffer, data.Length);
            return size == data.Length - TagSize ? size : throw new IOException("Noise authentication failed.");
        }
    }

    protected override bool ReleaseHandle()
    {
        ReleaseNative(handle);
        return true;
    }

    [LibraryImport(Library, EntryPoint = "rokat_noise_begin_v1")]
    private static unsafe partial nint BeginNative(byte* hello);

    [LibraryImport(Library, EntryPoint = "rokat_noise_finish_v1")]
    private static unsafe partial int FinishNative(NoiseChannel channel, byte* reply, byte* binding);

    [LibraryImport(Library, EntryPoint = "rokat_noise_accept_v1")]
    private static unsafe partial nint AcceptNative(byte* privateKey, byte* hello, byte* reply, byte* binding);

    [LibraryImport(Library, EntryPoint = "rokat_noise_seal_v1")]
    private static unsafe partial int SealNative(NoiseChannel channel, byte* input, int size, byte* output, int capacity);

    [LibraryImport(Library, EntryPoint = "rokat_noise_open_v1")]
    private static unsafe partial int OpenNative(NoiseChannel channel, byte* input, int size, byte* output, int capacity);

    [LibraryImport(Library, EntryPoint = "rokat_noise_free_v1")]
    private static partial void ReleaseNative(nint value);
}
