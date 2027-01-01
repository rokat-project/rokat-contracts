namespace Rokat.Contracts.Channels;

/// <summary>Requests a private subscription to one channel and optionally starts replay.</summary>
public sealed record SubscribeChannelRequest(Guid RequestId, Guid ChannelId, long AfterSequence = 0);

/// <summary>Requests removing a private channel subscription.</summary>
public sealed record UnsubscribeChannelRequest(Guid RequestId, Guid ChannelId);

/// <summary>Describes an active subscription and the permission snapshot used for it.</summary>
public sealed record ChannelSubscriptionDto(
    Guid ChannelId,
    bool IsSubscribed,
    long CurrentSequence,
    PermissionSnapshot Permissions);

/// <summary>Returns the result of a subscription command.</summary>
public sealed record SubscriptionResult(ChannelSubscriptionDto Subscription);

/// <summary>Captures effective permissions at a particular server revision.</summary>
public sealed record PermissionSnapshot(Guid ChannelId, ChannelPermission Permissions, long Revision);
