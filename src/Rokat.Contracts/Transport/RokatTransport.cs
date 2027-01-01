using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Rokat.Contracts.Protocol;

namespace Rokat.Contracts.Transport;

/// <summary>A verified per-connection identity. The underlying stream is never shared across transports.</summary>
public sealed record VerifiedChannel(Stream Stream, Uri Origin, ServerIdentity Identity);

/// <summary>A stable, non-secret indication of the stage at which a connection failed.</summary>
public sealed class RokatTransportException(string code, Exception? inner = null) : IOException(code, inner)
{
    public string Code { get; } = code;
}

/// <summary>Authenticates the current Rokat channel before any HTTP bytes, using the v1 transport contract.</summary>
public static class RokatTransport
{
    public const string UpgradePath = "/.well-known/rokat-transport";
    public const string UpgradeProtocol = "rokat/1";
    private const int RequestPrefix = 38;
    private const int IdentityPrefix = 111;
    private const int ResponseLength = IdentityPrefix + 64;
    private static ReadOnlySpan<byte> Magic => "RKT1"u8;

    public static Uri Origin(Uri endpoint)
    {
        return Origin(endpoint, ServerAddressPolicy.IsSupportedHost);
    }

    /// <summary>Normalizes a Rokat application endpoint with the explicit development LAN policy, if configured.</summary>
    public static Uri ApplicationOrigin(Uri endpoint) => Origin(endpoint, ApplicationAddressPolicy.IsSupportedHost);

    /// <summary>Normalizes a Rokat endpoint explicitly selected by a client.</summary>
    public static Uri ClientApplicationOrigin(Uri endpoint) => Origin(endpoint, ClientApplicationAddressPolicy.IsSupportedHost);

    private static Uri Origin(Uri endpoint, Func<Uri, bool> hostPolicy)
    {
        var scheme = endpoint.Scheme switch
        {
            "http" or "ws" => "http",
            "https" or "wss" => "https",
            _ => throw new RokatTransportException("PublicAddressRequired")
        };
        if (endpoint.UserInfo.Length != 0 || !hostPolicy(endpoint))
            throw new RokatTransportException("PublicAddressRequired");
        return new UriBuilder(scheme, endpoint.IdnHost.TrimEnd('.').ToLowerInvariant(),
            endpoint.IsDefaultPort ? -1 : endpoint.Port).Uri;
    }

    /// <summary>Starts on a connected socket for HTTP or an already validated TLS stream for HTTPS.</summary>
    internal static async ValueTask<VerifiedChannel> ConnectAsync(Stream raw, Uri origin,
        CancellationToken cancellationToken)
    {
        var binding = new byte[NoiseChannel.BindingSize];
        var stream = raw;
        try
        {
            if (origin.Scheme == "http")
                stream = await InitiateAsync(raw, binding, cancellationToken).ConfigureAwait(false);
            else if (origin.Scheme == "https")
                await UpgradeAsync(raw, origin, cancellationToken).ConfigureAwait(false);
            else throw ProtocolError();

            var name = Encoding.ASCII.GetBytes(origin.GetLeftPart(UriPartial.Authority));
            if (name.Length is < 1 or > 512) throw ProtocolError();
            var request = new byte[RequestPrefix + name.Length];
            Magic.CopyTo(request);
            RandomNumberGenerator.Fill(request.AsSpan(4, 32));
            BinaryPrimitives.WriteUInt16BigEndian(request.AsSpan(36), (ushort)name.Length);
            name.CopyTo(request, RequestPrefix);
            await SendAsync(stream, request, cancellationToken).ConfigureAwait(false);
            var response = new byte[ResponseLength];
            await stream.ReadExactlyAsync(response, cancellationToken).ConfigureAwait(false);
            return new VerifiedChannel(stream, origin, Verify(request, response, binding));
        }
        catch (Exception e)
        {
            await stream.DisposeAsync().ConfigureAwait(false);
            if (e is OperationCanceledException or RokatTransportException) throw;
            throw ProtocolError(e);
        }
    }

    /// <summary>Accepts only configured origins for the chosen entry point, including an optional signaling origin.</summary>
    public static async ValueTask<VerifiedChannel> AcceptAsync(Stream raw, TransportKeys keys,
        IReadOnlyCollection<Uri> allowedOrigins, bool upgradedTls, CancellationToken cancellationToken)
    {
        return await AcceptAsync(raw, keys, allowedOrigins, upgradedTls, cancellationToken, applicationEndpoint: false)
            .ConfigureAwait(false);
    }

    /// <summary>Accepts configured application origins; the caller explicitly selects the application policy.</summary>
    public static async ValueTask<VerifiedChannel> AcceptAsync(Stream raw, TransportKeys keys,
        IReadOnlyCollection<Uri> allowedOrigins, bool upgradedTls, CancellationToken cancellationToken,
        bool applicationEndpoint)
    {
        var binding = new byte[NoiseChannel.BindingSize];
        var stream = raw;
        try
        {
            if (!upgradedTls)
                stream = await RespondAsync(raw, keys, binding, cancellationToken).ConfigureAwait(false);
            var header = new byte[RequestPrefix];
            await stream.ReadExactlyAsync(header, cancellationToken).ConfigureAwait(false);
            var length = BinaryPrimitives.ReadUInt16BigEndian(header.AsSpan(36));
            if (!header.AsSpan(0, 4).SequenceEqual(Magic) || length is < 1 or > 512) throw ProtocolError();
            var request = new byte[RequestPrefix + length];
            header.CopyTo(request, 0);
            await stream.ReadExactlyAsync(request.AsMemory(RequestPrefix), cancellationToken).ConfigureAwait(false);
            var name = Encoding.ASCII.GetString(request, RequestPrefix, length);
            var origin = allowedOrigins.FirstOrDefault(item => item.Scheme == (upgradedTls ? "https" : "http") &&
                item.GetLeftPart(UriPartial.Authority).Equals(name, StringComparison.Ordinal));
            if (origin is null || !(applicationEndpoint ? ApplicationAddressPolicy.IsValidHttpOrigin(origin)
                    : ServerAddressPolicy.IsValidHttpOrigin(origin))) throw ProtocolError();
            var response = new byte[ResponseLength];
            Magic.CopyTo(response);
            keys.Identity.InstanceId.TryWriteBytes(response.AsSpan(4, 16), bigEndian: true, out _);
            Convert.FromBase64String(keys.Identity.PublicKey).CopyTo(response, 20);
            keys.Sign(Transcript(request, response, binding), response.AsSpan(IdentityPrefix));
            await SendAsync(stream, response, cancellationToken).ConfigureAwait(false);
            return new VerifiedChannel(stream, origin, keys.Identity);
        }
        catch
        {
            await stream.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    internal static ServerIdentity Verify(byte[] request, byte[] response, byte[] binding)
    {
        if (response.Length != ResponseLength || !response.AsSpan(0, 4).SequenceEqual(Magic)) throw ProtocolError();
        var id = new Guid(response.AsSpan(4, 16), bigEndian: true);
        var key = response.AsSpan(20, 91);
        if (id == Guid.Empty) throw ProtocolError();
        using var verifier = ECDsa.Create();
        verifier.ImportSubjectPublicKeyInfo(key, out var size);
        if (size != key.Length || verifier.ExportParameters(false).Curve.Oid.Value !=
            ECCurve.NamedCurves.nistP256.Oid.Value ||
            !verifier.VerifyData(Transcript(request, response, binding), response.AsSpan(IdentityPrefix),
                HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
            throw new RokatTransportException("ServerIdentityMismatch");
        return new ServerIdentity(id, Convert.ToBase64String(key));
    }

    private static byte[] Transcript(byte[] request, byte[] response, byte[] binding) =>
        [.. request, .. response.AsSpan(0, IdentityPrefix), .. binding];

    private static async ValueTask<Stream> InitiateAsync(Stream raw, byte[] binding, CancellationToken token)
    {
        var buffer = new byte[2 + NoiseChannel.ReplySize];
        BinaryPrimitives.WriteUInt16BigEndian(buffer, NoiseChannel.HelloSize);
        var channel = NoiseChannel.Begin(buffer.AsSpan(2, NoiseChannel.HelloSize));
        try
        {
            await SendAsync(raw, buffer.AsMemory(0, 2 + NoiseChannel.HelloSize), token).ConfigureAwait(false);
            await ReadHandshakeAsync(raw, buffer, NoiseChannel.ReplySize, token).ConfigureAwait(false);
            channel.Finish(buffer.AsSpan(2), binding);
            return new NoiseStream(raw, channel);
        }
        catch { channel.Dispose(); throw; }
    }

    private static async ValueTask<Stream> RespondAsync(Stream raw, TransportKeys keys, byte[] binding,
        CancellationToken token)
    {
        var hello = new byte[2 + NoiseChannel.HelloSize];
        await ReadHandshakeAsync(raw, hello, NoiseChannel.HelloSize, token).ConfigureAwait(false);
        var reply = new byte[2 + NoiseChannel.ReplySize];
        BinaryPrimitives.WriteUInt16BigEndian(reply, NoiseChannel.ReplySize);
        var channel = keys.Accept(hello.AsSpan(2), reply.AsSpan(2), binding);
        try
        {
            await SendAsync(raw, reply, token).ConfigureAwait(false);
            return new NoiseStream(raw, channel);
        }
        catch { channel.Dispose(); throw; }
    }

    private static async ValueTask ReadHandshakeAsync(Stream stream, byte[] buffer, int size, CancellationToken token)
    {
        await stream.ReadExactlyAsync(buffer.AsMemory(0, 2), token).ConfigureAwait(false);
        if (BinaryPrimitives.ReadUInt16BigEndian(buffer) != size) throw ProtocolError();
        await stream.ReadExactlyAsync(buffer.AsMemory(2, size), token).ConfigureAwait(false);
    }

    private static async ValueTask SendAsync(Stream stream, ReadOnlyMemory<byte> message, CancellationToken token)
    {
        await stream.WriteAsync(message, token).ConfigureAwait(false);
        await stream.FlushAsync(token).ConfigureAwait(false);
    }

    private static async ValueTask UpgradeAsync(Stream stream, Uri origin, CancellationToken token)
    {
        var request = $"GET {UpgradePath} HTTP/1.1\r\nHost: {origin.Authority}\r\nConnection: Upgrade\r\n" +
                      $"Upgrade: {UpgradeProtocol}\r\n\r\n";
        await SendAsync(stream, Encoding.ASCII.GetBytes(request), token).ConfigureAwait(false);
        var buffer = new byte[8192];
        for (var length = 0; length < buffer.Length;)
        {
            var count = await stream.ReadAsync(buffer.AsMemory(length), token).ConfigureAwait(false);
            if (count == 0) throw ProtocolError();
            length += count;
            if (!buffer.AsSpan(0, length).EndsWith("\r\n\r\n"u8)) continue;
            var lines = Encoding.ASCII.GetString(buffer, 0, length - 4).Split("\r\n");
            if (lines[0].StartsWith("HTTP/1.1 101 ", StringComparison.Ordinal) &&
                HasHeader(lines, "Connection", "Upgrade") && HasHeader(lines, "Upgrade", UpgradeProtocol)) return;
            throw ProtocolError();
        }
        throw ProtocolError();
    }

    private static bool HasHeader(string[] lines, string name, string value)
    {
        var matching = lines.Skip(1).Where(l => l.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase)).ToArray();
        return matching.Length == 1 && matching[0][(name.Length + 1)..].Trim().Equals(value,
            StringComparison.OrdinalIgnoreCase);
    }

    private static RokatTransportException ProtocolError(Exception? cause = null) =>
        new("SecureProtocolRequired", cause);
}
