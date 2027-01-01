using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

namespace Rokat.Contracts.Updates;

/// <summary>Authenticates release bytes before exposing package names, versions, URLs or database schema metadata.</summary>
public static class ReleaseManifestVerifier
{
    public const string Client = "rokat-client";
    public const string Server = "rokat-server";
    public const string ManifestName = "rokat-release.json";
    public const int MaximumResponseBytes = 1024 * 1024;
    public static readonly TimeSpan CacheLifetime = TimeSpan.FromHours(12);
    private static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(5);

    public static string[] EmbeddedKeys(Assembly assembly) =>
        assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Where(item => item.Key == "RokatReleaseKeys")
            .SelectMany(item => (item.Value ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries)).ToArray();

    public static StablePointer ReadPointer(ReadOnlySpan<byte> json, string product,
        IEnumerable<string> trustedKeys, DateTimeOffset now, out ReleaseManifest release)
    {
        ValidateLength(json);
        try
        {
            var pointer = JsonSerializer.Deserialize(json, ReleaseJsonContext.Default.StablePointer);
            if (pointer is null || pointer.CheckedAt.Kind != DateTimeKind.Utc ||
                pointer.ExpiresAt.Kind != DateTimeKind.Utc || pointer.CheckedAt > now.UtcDateTime + ClockSkew ||
                pointer.ExpiresAt <= now.UtcDateTime || pointer.ExpiresAt <= pointer.CheckedAt ||
                pointer.ExpiresAt - pointer.CheckedAt > CacheLifetime)
                throw new InvalidDataException("Stale or invalid stable release pointer.");

            release = Verify(pointer.Manifest, product, trustedKeys, now);
            if (release.PublishedAt > pointer.CheckedAt + ClockSkew)
                throw new InvalidDataException("Release postdates its verification.");
            return pointer;
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("Invalid stable pointer.", error);
        }
    }

    public static ReleaseManifest Verify(ReadOnlySpan<byte> envelope, string product,
        IEnumerable<string> trustedKeys, DateTimeOffset now)
    {
        ValidateLength(envelope);
        try
        {
            var signed = JsonSerializer.Deserialize(envelope, ReleaseJsonContext.Default.SignedRelease);
            return Verify(signed ?? throw new InvalidDataException("Missing release envelope."), product, trustedKeys, now);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("Invalid release envelope.", error);
        }
    }

    public static ReleaseManifest Verify(SignedRelease signed, string product,
        IEnumerable<string> trustedKeys, DateTimeOffset now)
    {
        try
        {
            var bytes = Decode(signed.Payload);
            var signature = Decode(signed.Signature);
            foreach (var encodedKey in trustedKeys)
            {
                var key = Decode(encodedKey);
                using var rsa = RSA.Create();
                rsa.ImportSubjectPublicKeyInfo(key, out var consumed);
                if (consumed != key.Length || rsa.KeySize < 3072 ||
                    !rsa.VerifyData(bytes, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)) continue;

                var release = JsonSerializer.Deserialize(bytes, ReleaseJsonContext.Default.ReleaseManifest);
                if (release is null || release.KeyId != Convert.ToHexStringLower(SHA256.HashData(key)))
                    throw new InvalidDataException("Release signing key ID mismatch.");
                ValidateRelease(release, product, now.UtcDateTime);
                return release;
            }

            throw new InvalidDataException("Missing trust anchor or invalid release signature.");
        }
        catch (Exception error) when (error is JsonException or CryptographicException or FormatException)
        {
            throw new InvalidDataException("Malformed signed release.", error);
        }
    }

    public static void CheckSuccessor(ReleaseManifest? previous, ReleaseManifest candidate)
    {
        if (previous is null) return;
        var order = Version.Parse(candidate.Version).CompareTo(Version.Parse(previous.Version));
        if (candidate.Product != previous.Product || order < 0 || candidate.PublishedAt < previous.PublishedAt ||
            (order == 0 && !JsonSerializer.SerializeToUtf8Bytes(previous, ReleaseJsonContext.Default.ReleaseManifest)
                .AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(candidate, ReleaseJsonContext.Default.ReleaseManifest))))
            throw new InvalidDataException("Release rollback or replacement rejected.");
    }

    private static void ValidateRelease(ReleaseManifest release, string product, DateTime now)
    {
        if (product is not (Client or Server) || release.Product != product ||
            release.SchemaVersion != 1 || release.Channel != "stable" ||
            !Version.TryParse(release.Version, out var version) || version.Build < 0 || version.Revision >= 0 ||
            version.ToString() != release.Version || release.Tag != $"v{version}" || !Hex(release.Revision, 40) ||
            release.Page != $"https://github.com/rokat-project/{product}/releases/tag/{release.Tag}" ||
            release.Notes.Length > 65536 || release.PublishedAt.Kind != DateTimeKind.Utc ||
            release.PublishedAt > now + ClockSkew)
            throw new InvalidDataException("Invalid stable release identity.");

        var client = product == Client;
        if (client ? release.Server is not null : !ValidServer(release.Server))
            throw new InvalidDataException("Invalid server release metadata.");

        var prefix = $"Rokat-server-{version}-";
        var expected = client
            ? new Dictionary<string, string> { ["client"] = $"Rokat-{version}-{release.Revision[..7]}-win-x64-native-aot.zip" }
            : new Dictionary<string, string>
            {
                ["native"] = $"{prefix}{release.Revision[..7]}-linux-x64.tar.gz",
                ["compose"] = $"{prefix}{release.Revision[..12]}-linux-x64-compose.tar.gz",
                ["proxmox"] = "rokat-proxmox.sh"
            };
        foreach (var asset in release.Assets)
        {
            if (asset is null || !expected.Remove(asset.Kind, out var name) || asset.Name != name ||
                asset.Os != (client ? "windows" : "linux") || asset.Architecture != "x64" ||
                asset.Url != $"https://github.com/rokat-project/{product}/releases/download/{release.Tag}/{name}" ||
                asset.Size is <= 0 or > 2147483648L || !Hex(asset.Sha256, 64))
                throw new InvalidDataException("Invalid release asset.");
        }
        if (expected.Count != 0) throw new InvalidDataException("Incomplete release.");
    }

    private static bool ValidServer(ServerRelease? server) => server is { DatabaseSchemaVersion: > 0 } &&
        Image(server.ServerImage, "rokat-server") && Image(server.SfuImage, "rokat-sfu");

    private static bool Image(string image, string name)
    {
        var prefix = $"ghcr.io/rokat-project/{name}@sha256:";
        return image.StartsWith(prefix, StringComparison.Ordinal) && Hex(image[prefix.Length..], 64);
    }

    private static bool Hex(string value, int length) =>
        value.Length == length && !value.AsSpan().ContainsAnyExcept("0123456789abcdef");

    private static void ValidateLength(ReadOnlySpan<byte> data)
    {
        if (data.Length is 0 or > MaximumResponseBytes)
            throw new InvalidDataException("Invalid release metadata length.");
    }

    private static byte[] Decode(string value)
    {
        if (value.Length is 0 or > MaximumResponseBytes) throw new InvalidDataException("Invalid Base64 length.");
        var decoded = Convert.FromBase64String(value);
        if (Convert.ToBase64String(decoded) != value) throw new InvalidDataException("Non-canonical Base64 encoding.");
        return decoded;
    }
}
