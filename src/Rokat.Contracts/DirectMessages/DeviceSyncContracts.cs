namespace Rokat.Contracts.DirectMessages;

/// <summary>Bounds transient data that never enters the direct-message delivery queue.</summary>
public static class DeviceSyncLimits
{
    public const int MaxPayloadCharacters = 22_528;
}

public enum DeviceSyncKind { Request, Confirm, Data, Acknowledge, Complete, Cancel }

public sealed record DeviceSyncFrame(Guid InboxId, Guid RecipientInboxId, Guid TransferId, DeviceSyncKind Kind,
    int Sequence, string Payload)
{
    public override string ToString() => nameof(DeviceSyncFrame);
}
