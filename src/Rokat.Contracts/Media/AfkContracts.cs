namespace Rokat.Contracts.Media;

public sealed record AfkSettingsDto(Guid? ChannelId, string Name = "АФК", int TimeoutMinutes = 15, long Version = 1)
{
    public bool Enabled => ChannelId.HasValue;
}

public sealed record UpdateAfkSettingsRequest(
    Guid RequestId,
    bool Enabled,
    string Name,
    int TimeoutMinutes,
    long ExpectedVersion);

public sealed record AfkPlacementDto(Guid ChannelId, string Name, Guid SessionId);

public sealed record AfkStateResponse(AfkSettingsDto Settings, AfkPlacementDto? Placement,
    Guid? MovedToChannelId = null, string? MovedToChannelName = null);

public sealed record ReportActivityRequest(Guid RequestId, bool IsActive, Guid? VoiceSessionId, long SettingsVersion,
    int? InteractionAgeMilliseconds = null);

public sealed record EnterAfkRequest(Guid RequestId, Guid ChannelId, Guid? ExpectedExistingSessionId = null);
