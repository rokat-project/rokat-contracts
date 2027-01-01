using System.Security.Cryptography;
using System.Text.Json;

namespace Rokat.Contracts.Updates;

/// <summary>Checks the public GitHub release document and binds it to the signed manifest and uploaded packages.</summary>
public sealed class GitHubReleaseMetadata
{
    private readonly Dictionary<string, (long Size, string Digest)> _files = new(StringComparer.Ordinal);
    private readonly string _product;
    private readonly string _tag;

    private GitHubReleaseMetadata(JsonElement root, string product)
    {
        _product = product;
        _tag = Text(root, "tag_name");
        var prefix = $"https://github.com/rokat-project/{product}/releases";
        if (product is not (ReleaseManifestVerifier.Client or ReleaseManifestVerifier.Server) ||
            !_tag.StartsWith('v') || !Version.TryParse(_tag.AsSpan(1), out var version) ||
            version.Build < 0 || version.Revision >= 0 || _tag != $"v{version}" ||
            Text(root, "html_url") != $"{prefix}/tag/{_tag}" ||
            !root.TryGetProperty("draft", out var draft) || draft.ValueKind != JsonValueKind.False ||
            !root.TryGetProperty("prerelease", out var preview) || preview.ValueKind != JsonValueKind.False ||
            !root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("Expected a published stable GitHub release.");

        foreach (var asset in assets.EnumerateArray())
        {
            var name = Text(asset, "name");
            if (name != ReleaseManifestVerifier.ManifestName && name != "rokat-proxmox.sh" &&
                !name.EndsWith(".zip", StringComparison.Ordinal) && !name.EndsWith(".tar.gz", StringComparison.Ordinal)) continue;
            var digest = Text(asset, "digest");
            if (Text(asset, "state") != "uploaded" ||
                Text(asset, "browser_download_url") != $"{prefix}/download/{_tag}/{name}" ||
                !digest.StartsWith("sha256:", StringComparison.Ordinal) || digest.Length != 71 ||
                digest.AsSpan(7).ContainsAnyExcept("0123456789abcdef") || !asset.TryGetProperty("size", out var size) ||
                size.ValueKind != JsonValueKind.Number || !size.TryGetInt64(out var length) || length <= 0 ||
                !_files.TryAdd(name, (length, digest[7..])))
                throw new InvalidDataException("Invalid or ambiguous GitHub release asset.");
        }

        if (!_files.TryGetValue(ReleaseManifestVerifier.ManifestName, out var metadata) ||
            metadata.Size > ReleaseManifestVerifier.MaximumResponseBytes)
            throw new InvalidDataException("Missing or oversized GitHub release manifest.");
        ManifestUrl = new Uri($"{prefix}/download/{_tag}/{ReleaseManifestVerifier.ManifestName}");
    }

    public Uri ManifestUrl { get; }

    public static GitHubReleaseMetadata Read(ReadOnlyMemory<byte> json, string product)
    {
        if (json.Length is 0 or > ReleaseManifestVerifier.MaximumResponseBytes)
            throw new InvalidDataException("Invalid GitHub response length.");
        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowDuplicateProperties = false });
            return new GitHubReleaseMetadata(document.RootElement, product);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("Malformed GitHub response.", error);
        }
    }

    public ReleaseManifest Verify(ReadOnlySpan<byte> envelope, IEnumerable<string> trustedKeys, DateTimeOffset now)
    {
        if (_files[ReleaseManifestVerifier.ManifestName] != (envelope.Length, Convert.ToHexStringLower(SHA256.HashData(envelope))))
            throw new InvalidDataException("GitHub manifest hash or length mismatch.");

        var release = ReleaseManifestVerifier.Verify(envelope, _product, trustedKeys, now);
        if (release.Tag != _tag || release.Assets.Length + 1 != _files.Count ||
            !release.Assets.All(asset => _files.TryGetValue(asset.Name, out var file) && file == (asset.Size, asset.Sha256)))
            throw new InvalidDataException("GitHub release and signed manifest disagree.");
        return release;
    }

    private static string Text(JsonElement obj, string name) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var value) &&
        value.ValueKind == JsonValueKind.String ? value.GetString()! :
            throw new InvalidDataException($"Missing GitHub property '{name}'.");
}
