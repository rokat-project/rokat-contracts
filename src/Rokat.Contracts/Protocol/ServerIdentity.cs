using System.Security.Cryptography;

namespace Rokat.Contracts.Protocol;

/// <summary>Public, stable identity of a Rokat instance, independent of its TLS certificate and Noise keys.</summary>
public sealed record ServerIdentity(Guid InstanceId, string PublicKey)
{
    public static bool IsValidPublicKey(string? value)
    {
        if (value is not { Length: 124 }) return false;
        Span<byte> key = stackalloc byte[91];
        if (!Convert.TryFromBase64String(value, key, out var size) || size != key.Length ||
            Convert.ToBase64String(key) != value) return false;
        try
        {
            using var verifier = ECDsa.Create();
            verifier.ImportSubjectPublicKeyInfo(key, out var read);
            return read == key.Length && verifier.ExportParameters(false).Curve.Oid.Value ==
                ECCurve.NamedCurves.nistP256.Oid.Value;
        }
        catch (CryptographicException) { return false; }
    }
}
