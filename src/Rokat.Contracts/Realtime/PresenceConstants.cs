namespace Rokat.Contracts.Realtime;

/// <summary>Defines the shared desktop heartbeat cadence and server online expiry.</summary>
public static class PresenceConstants
{
    public static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan OnlineTimeToLive = TimeSpan.FromSeconds(120);
}
