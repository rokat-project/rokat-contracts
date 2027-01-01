namespace Rokat.Contracts.Operations;

public sealed record NetworkOptionsDto(
    bool Enabled = true,
    bool Profiles = true,
    bool Recommendations = true,
    bool Publication = true,
    long QuotaBytes = 104857600,
    string Categories = "",
    string Tags = "",
    string Language = "",
    string Description = "");

public sealed record NetworkCapabilitiesDto(
    bool Enabled,
    bool Profiles,
    bool Recommendations,
    bool Publication,
    bool Discoverable,
    int RetentionDays);

public sealed record NetworkSettingsDto(
    Guid InstanceId,
    long Revision,
    NetworkOptionsDto Options,
    long ProfileBytes,
    long RecommendationBytes,
    int CopyCount,
    int RetentionDays,
    bool PasswordRequired,
    string? PublicAddress,
    long? RecommendationCount = null);

public sealed record NetworkConfirmationDto(
    Guid InstanceId,
    long Revision,
    NetworkOptionsDto Options,
    bool OverQuota);

public sealed record UpdateNetworkSettingsRequest(
    Guid InstanceId,
    long ExpectedRevision,
    NetworkOptionsDto Options,
    NetworkConfirmationDto? Confirmation = null);

public sealed record NetworkDeviceKeyDto(
    Guid DeviceId,
    byte[] PublicKey);

public sealed record NetworkKeyWrapDto(
    Guid DeviceId,
    byte[] Envelope);

public sealed record NetworkProfileStateDto(
    long Revision,
    Guid Generation,
    bool Deleted,
    DateTimeOffset? UpdatedAt,
    Guid? LastRequestId,
    IReadOnlyList<NetworkDeviceKeyDto> Devices,
    byte[]? DeviceEnvelope);

public sealed record NetworkProfileDto(
    Guid InstanceId,
    Guid UserId,
    long Revision,
    Guid Generation,
    DateTimeOffset UpdatedAt,
    byte[] Payload)
{
    public override string ToString() => nameof(NetworkProfileDto);
}

public sealed record NetworkRecoverRequest(
    byte[] Locator,
    byte[] Proof)
{
    public override string ToString() => nameof(NetworkRecoverRequest);
}

public sealed record NetworkWriteProfileRequest(
    Guid RequestId,
    long ExpectedRevision,
    Guid ExpectedGeneration,
    Guid Generation,
    byte[] Locator,
    byte[] Proof,
    byte[]? Payload,
    bool Resume,
    byte[]? DevicePublicKey,
    IReadOnlyList<NetworkKeyWrapDto>? Envelopes)
{
    public override string ToString() => nameof(NetworkWriteProfileRequest);
}

public sealed record NetworkDeleteProfileRequest(
    Guid RequestId,
    long ExpectedRevision,
    Guid ExpectedGeneration);

public sealed record NetworkContributionStateDto(
    long Revision,
    bool Participating,
    long DecisionRevision,
    Guid? LastRequestId,
    byte[]? Digest);

public sealed record NetworkContributionRequest(
    Guid RequestId,
    long ExpectedRevision,
    long ExpectedDecisionRevision,
    bool? Participating,
    long DecisionRevision,
    IReadOnlyList<byte[]> Entries)
{
    public override string ToString() => nameof(NetworkContributionRequest);
}

public sealed record NetworkPageDto(
    IReadOnlyList<byte[]> Entries,
    string? NextCursor)
{
    public override string ToString() => nameof(NetworkPageDto);
}

public sealed record NetworkCardDto(
    Guid InstanceId,
    string Name,
    string? Description,
    int MemberCount,
    int OnlineCount,
    byte[]? Icon,
    string? IconContentType,
    bool PasswordRequired,
    bool Discoverable)
{
    /// <summary>Observed by a direct, anonymous preview only. Never serialized or distributed in recommendations.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? IdentityKey { get; init; }
}
