using System.Text.Json.Serialization;
using Rokat.Contracts.Realtime;

namespace Rokat.Contracts.Security;

public sealed record ConnectRequest(
    Guid RequestId,
    string DisplayName,
    string? ServerPassword,
    string? ProfileSecret,
    HardwareFingerprintDto? HardwareFingerprint = null)
{
    public Guid InstanceId { get; init; }
    public Guid CancellationId { get; init; }
    public string? ConnectionLinkCode { get; init; }
    public PresenceStatus? SelectedPresence { get; init; }
    public string? ClientVersion { get; init; }
    public Guid DeviceId { get; init; }
    public string? DeviceSecret { get; init; }
    public string? ProfileIdentityPublicKey { get; init; }
    public string? DeviceName { get; init; }

    public override string ToString() => $"{nameof(ConnectRequest)} {{ RequestId = {RequestId:D} }}";

    /// <summary>Validates the bounded connection envelope and optional fingerprint.</summary>
    public void Validate()
    {
        if (RequestId == Guid.Empty || InstanceId == Guid.Empty)
            throw new ArgumentException("RequestId and InstanceId are required.");
        if (string.IsNullOrWhiteSpace(DisplayName) || DisplayName.Length > 128)
            throw new ArgumentException("The display name is invalid.", nameof(DisplayName));
        if (ServerPassword?.Length > 512)
            throw new ArgumentException("The server password is invalid.", nameof(ServerPassword));
        if (ProfileSecret?.Length > 512)
            throw new ArgumentException("The profile secret is invalid.", nameof(ProfileSecret));
        if (DeviceSecret is { Length: > 128 } ||
            (DeviceId != Guid.Empty) != !string.IsNullOrWhiteSpace(DeviceSecret))
            throw new ArgumentException("The device credential is invalid.", nameof(DeviceSecret));
        if (ProfileIdentityPublicKey is { Length: > 1024 })
            throw new ArgumentException("The profile identity public key is invalid.", nameof(ProfileIdentityPublicKey));
        if (DeviceName is { Length: > 80 })
            throw new ArgumentException("The device name is invalid.", nameof(DeviceName));
        if (ConnectionLinkCode is { Length: not 32 } ||
            ConnectionLinkCode?.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not '-' and not '_') == true)
            throw new ArgumentException("The connection link reference is invalid.");
        HardwareFingerprint?.Validate();
        ClientVersionField.Validate(ClientVersion);
        if (SelectedPresence is { } presence && (!Enum.IsDefined(presence) || presence == PresenceStatus.Offline))
            throw new ArgumentException("The selected presence is invalid.");
    }
}

public sealed record ConnectResponse(
    Guid UserId,
    string DisplayName,
    string? ProfileSecret,
    SessionTokenResponse Session,
    bool SetupRequired = false,
    Guid DeviceId = default)
{
    public override string ToString() => $"{nameof(ConnectResponse)} {{ UserId = {UserId:D} }}";
}

public sealed record DeviceDto(Guid DeviceId, string Name, DateTimeOffset CreatedAt,
    DateTimeOffset? LastSeenAt, bool IsCurrent, bool IsOnline)
{
    [JsonRequired]
    public DeviceNotificationMode NotificationMode { get; init; }
}
public sealed record RenameDeviceRequest(Guid RequestId, string Name);
public sealed record DeviceListResponse(IReadOnlyList<DeviceDto> Devices, Guid? ActiveDeviceId = null)
{
    [JsonRequired]
    public DeviceNotificationMode ProfileNotificationMode { get; init; }
    public Guid? SelectedNotificationDeviceId { get; init; }
}

/// <summary>Validates the optional client-reported build version.</summary>
internal static class ClientVersionField
{
    internal static void Validate(string? version)
    {
        if (version is not null && (version.Length is < 1 or > 128 ||
                                    version.Any(character => !char.IsAsciiLetterOrDigit(character) &&
                                                             character is not '.' and not '-' and not '+')))
            throw new ArgumentException("The client version is invalid.", nameof(version));
    }
}

public sealed record LogoutRequest(Guid RequestId);

public sealed record CancelConnectionRequest(Guid RequestId, Guid CancellationId);

/// <summary>Carries the current session credential without including it in diagnostic text.</summary>
public sealed record SessionTokenResponse(
    string SessionToken,
    DateTimeOffset ExpiresAt,
    long PasswordVersion,
    Guid UserId,
    Guid SessionId)
{
    public override string ToString() => $"{nameof(SessionTokenResponse)} {{ SessionId = {SessionId:D} }}";
}
