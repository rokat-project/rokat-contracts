using System.Security.Cryptography;
using Rokat.Contracts.Protocol;

namespace Rokat.Contracts.Transport;

/// <summary>Private material for a single service. Storage and recovery are owned by the hosting application.</summary>
public sealed class TransportKeys : IDisposable
{
    private readonly ECDsa _signer;
    private readonly byte[] _noise;
    private readonly Lock _gate = new();
    private bool _disposed;
    public ServerIdentity Identity { get; }

    private TransportKeys(Guid instanceId, ECDsa signer, byte[] noise)
    {
        if (instanceId == Guid.Empty || noise.Length != 32 || !noise.AsSpan().ContainsAnyExcept((byte)0))
            throw new CryptographicException("Invalid transport keys.");
        var publicKey = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo());
        if (!ServerIdentity.IsValidPublicKey(publicKey)) throw new CryptographicException("Invalid identity key.");
        _signer = signer;
        _noise = noise;
        Identity = new ServerIdentity(instanceId, publicKey);
    }

    public static TransportKeys Create(Guid instanceId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(instanceId, Guid.Empty);
        return new TransportKeys(instanceId, ECDsa.Create(ECCurve.NamedCurves.nistP256),
            RandomNumberGenerator.GetBytes(32));
    }

    public static TransportKeys Import(Guid instanceId, ReadOnlySpan<byte> identityPkcs8, ReadOnlySpan<byte> noise)
    {
        var signer = ECDsa.Create();
        try
        {
            signer.ImportPkcs8PrivateKey(identityPkcs8, out var bytes);
            if (bytes != identityPkcs8.Length) throw new CryptographicException("Invalid identity key.");
            return new TransportKeys(instanceId, signer, noise.ToArray());
        }
        catch { signer.Dispose(); throw; }
    }

    public byte[] ExportIdentityPrivateKey()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _signer.ExportPkcs8PrivateKey();
        }
    }

    public byte[] ExportNoisePrivateKey()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _noise.ToArray();
        }
    }

    internal void Sign(ReadOnlySpan<byte> transcript, Span<byte> signature)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _signer.SignData(transcript, signature, HashAlgorithmName.SHA256,
                DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        }
    }

    internal NoiseChannel Accept(ReadOnlySpan<byte> hello, Span<byte> reply, Span<byte> binding)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return NoiseChannel.Accept(_noise, hello, reply, binding);
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _signer.Dispose();
            CryptographicOperations.ZeroMemory(_noise);
        }
    }
}
