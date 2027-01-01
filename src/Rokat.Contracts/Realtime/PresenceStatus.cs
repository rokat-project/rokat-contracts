namespace Rokat.Contracts.Realtime;

public enum PresenceStatus
{
    Offline,
    Online,
    Away,
    DoNotDisturb,
    Invisible
}

public sealed record UpdatePresenceRequest(Guid RequestId, PresenceStatus Status);
