namespace Rokat.Contracts;

public sealed record QuickNotificationRequest(Guid RecipientUserId, Guid? VoiceChannelId = null,
    string? Message = null);

public sealed record QuickNotificationReceived(Guid SenderUserId, string SenderDisplayName, Guid? VoiceChannelId = null,
    string? VoiceChannelName = null, string? Message = null);

/// <summary>Defines the shared input limit for a personal notification.</summary>
public static class QuickNotificationLimits
{
    public const int MaximumMessageLength = 200;
}
