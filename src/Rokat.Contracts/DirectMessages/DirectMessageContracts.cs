namespace Rokat.Contracts.DirectMessages;

/// <summary>Defines transport bounds and the app hub used by private conversations.</summary>
public static class DirectMessageLimits
{
    public const string DirectMessagesHubPath = "/hubs/v1/direct-messages";
    public const int MaxEnvelopeCharacters = 98_304;
    public const int MaxSignalCharacters = 24_576;
    public const int MaxPageSize = 50;
    public const int MaxOneTimeKeys = 32;
    // 80 maximum-sized copies with their JSON framing still fit the 8 MiB envelope request limit.
    // This supports 81 installations across the two profiles, including the sender's current one.
    public const int MaxCopies = 80;
}

public enum DirectMessageDeliveryStatus
{
    Unknown = 0,
    Queued = 1,
    Delivered = 2,
    Expired = 3,
    Rejected = 4,
    Read = 5
}

public sealed record DirectMessageTurnServerDto(
    IReadOnlyList<string> Urls,
    string Username,
    string Credential,
    int RelayPortMin,
    int RelayPortMax);

public sealed record DirectMessageCapabilityDto(string? StunUrl, DirectMessageTurnServerDto? TurnServer = null);

public sealed record DirectMessagePublicIdentity(string Curve25519IdentityKey, string Ed25519IdentityKey);

public sealed record DirectMessagePreKey(string KeyId, string PublicKey, string Signature);

public sealed record PublishDirectMessageKeysRequest(
    Guid InboxId, long ExpectedGeneration, DirectMessagePublicIdentity Identity,
    DirectMessagePreKey FallbackKey, IReadOnlyList<DirectMessagePreKey> OneTimeKeys, bool Activate,
    string ProfilePublicKey, string DeviceSignature);

public sealed record DirectMessageInboxDto(Guid InboxId, long Generation);

public sealed record DirectMessageDeviceDto(
    Guid InboxId, Guid DeviceId, string Name, DirectMessagePublicIdentity Identity,
    long Generation, bool IsOnline, string ProfilePublicKey, string DeviceSignature);

public sealed record DirectMessagePeerDto(
    Guid UserId, string DisplayName, bool IsBlocked, IReadOnlyList<DirectMessageDeviceDto> Devices);

public sealed record SetDirectMessageBlockRequest(Guid InboxId, bool Blocked);

public sealed record ClaimDirectMessagePreKeyRequest(
    Guid InboxId, long ExpectedGeneration, Guid RequestId, Guid RecipientInboxId);

public sealed record DirectMessageKeyBundleDto(
    DirectMessagePublicIdentity Identity, long Generation, DirectMessagePreKey PreKey, bool IsFallback);

public sealed record DirectMessageCopy(
    Guid RecipientInboxId, long RecipientGeneration, string SessionId, int MessageType, string Ciphertext);

public sealed record SendDirectMessageRequest(
    Guid InboxId, Guid RecipientUserId, Guid EnvelopeId, IReadOnlyList<DirectMessageCopy> Copies);

public sealed record DirectMessageReceiptDto(Guid EnvelopeId, DirectMessageDeliveryStatus Status, DateTimeOffset? ExpiresAtUtc);

public sealed record DirectMessageEnvelopeDto(
    long Sequence, Guid SenderUserId, Guid EnvelopeId, DirectMessagePublicIdentity SenderIdentity,
    long SenderGeneration, long RecipientGeneration, string SessionId, int MessageType, string Ciphertext,
    DateTimeOffset ExpiresAtUtc, Guid SenderInboxId, Guid ConversationUserId, bool? NotificationTarget = null);

public sealed record DirectMessagePageDto(IReadOnlyList<DirectMessageEnvelopeDto> Items);

public sealed record DirectMessageInboxRequest(Guid InboxId);

public sealed record WatchDirectMessagesRequest(Guid InboxId);

public sealed record DirectMessagesChangedNotice(Guid? BlockPeerId = null);

public sealed record RelayDirectMessageSignalRequest(
    Guid InboxId, Guid RecipientUserId, long RecipientGeneration, Guid TransferId, string SessionId, int MessageType,
    string Ciphertext, Guid RecipientInboxId, Guid InvitationId, DirectSignalAction Action);

public sealed record DirectMessageSignalNotice(
    Guid SenderUserId, DirectMessagePublicIdentity SenderIdentity, long SenderGeneration, long RecipientGeneration,
    Guid TransferId, string SessionId, int MessageType, string Ciphertext, Guid SenderInboxId,
    Guid InvitationId, DirectSignalAction Action);

public sealed record DirectMessagePeerLeaseRequest(Guid InboxId, Guid PeerUserId, long PeerGeneration,
    Guid PeerInboxId, Guid InvitationId);

public enum DirectSignalAction { Signal, InviteCall, OfferFile, Accept, Decline, End }

public enum DirectInvitationState { Unavailable, Ringing, Accepted, Declined, Expired, Ended }

public sealed record DirectInvitationRequest(Guid InboxId, Guid InvitationId);

public sealed record DirectInvitationNotice(Guid InvitationId, DirectInvitationState State, Guid AcceptedInboxId,
    string? AcceptedDeviceName);
