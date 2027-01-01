using System.Text.Json.Serialization;

namespace Rokat.Contracts.Updates;

public sealed record ReleaseFile(string Kind, string Os, string Architecture, string Name, string Url,
    long Size, string Sha256);

public sealed record ServerRelease(int DatabaseSchemaVersion, string ServerImage, string SfuImage);

public sealed record ReleaseManifest(int SchemaVersion, string Product, string Channel, string Version,
    string Tag, string Revision, DateTime PublishedAt, string Page, string Notes, string KeyId,
    ReleaseFile[] Assets, ServerRelease? Server = null);

public sealed record SignedRelease(string Payload, string Signature);

public sealed record StablePointer(DateTime CheckedAt, DateTime ExpiresAt, SignedRelease Manifest);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    AllowDuplicateProperties = false, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
[JsonSerializable(typeof(ReleaseManifest))]
[JsonSerializable(typeof(SignedRelease))]
[JsonSerializable(typeof(StablePointer))]
public sealed partial class ReleaseJsonContext : JsonSerializerContext;
