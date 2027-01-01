namespace Rokat.Contracts.Realtime;

/// <summary>One monotonically increasing profile read position for a channel or forum topic.</summary>
public sealed record ProfileReadPositionDto(Guid ScopeId, long Sequence);

/// <summary>Requests a profile-wide read position update. Older positions are ignored.</summary>
public sealed record UpdateProfileReadPositionRequest(Guid RequestId, Guid ScopeId, long Sequence);

/// <summary>Notification routing preference for messages and mentions on this device.</summary>
public enum DeviceNotificationMode
{
    AllDevices = 0,
    ActiveDeviceOnly = 1,
    ThisDeviceOnly = 2,
    Disabled = 3
}

/// <summary>Selects the message destination within the current server profile.</summary>
public sealed record UpdateDeviceNotificationModeRequest(DeviceNotificationMode Mode)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Guid? TargetDeviceId { get; init; }
}

/// <summary>Updates other connected installations after a committed profile setting or activity change.</summary>
public sealed record ProfileSettingsChangedNotice(ProfileReadPositionDto? ReadPosition = null,
    ProfileChannelPreferenceDto? ChannelPreference = null, bool RoutingChanged = false, DeviceRoutingDto? Routing = null);

/// <summary>One installation's notification policy and the active device from the same server decision.</summary>
public sealed record DeviceRoutingDto(Guid DeviceId, Guid? ActiveDeviceId, DeviceNotificationMode Mode, long Revision);

/// <summary>Profile-wide channel preferences synchronized across registered devices.</summary>
public sealed record ProfileChannelPreferenceDto(Guid ScopeId, bool IsMuted);

/// <summary>Changes one channel or topic mute setting for the current profile.</summary>
public sealed record UpdateProfileChannelPreferenceRequest(Guid RequestId, Guid ScopeId, bool IsMuted);
