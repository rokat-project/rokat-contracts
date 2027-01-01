# AppHub methods

Normative positional signatures for `/hubs/v1/app`. JSON uses camelCase and numeric enums.
Schemas are in [signalr-schemas.json](signalr-schemas.json), under `$defs` by the exact type name.
Shared DTO and enum definitions refer to [openapi.yaml](openapi.yaml). Type names below are schema keys, not CLR requirements.

## AddReaction

Adds a reaction. Positional arguments: channelId, messageId, request.

```text
AddReaction(channelId: Guid, messageId: Guid, request: ReactionRequest)
```

Arguments: 1: `channelId` → `Guid`; 2: `messageId` → `Guid`; 3: `request` → `ReactionRequest`.
Result: `ReactionMutationResult`.

## DeleteMessage

Deletes a message after checking permissions and the expected version. Moderator identifies a moderation action.

```text
DeleteMessage(request: DeleteMessageRequest)
```

Arguments: 1: `request` → `DeleteMessageRequest`.
Result: `DeleteMessageResult`.

## EditMessage

Atomically edits text and removes attachment links after checking authorship, permissions and ExpectedVersion.
`removedAttachmentIds` contains up to ten distinct attachment-link IDs belonging to this message, not file IDs.
Omit it or pass null/an empty list to preserve attachments. Unknown links and duplicates produce MessageInvalid;
list order does not affect request idempotency. Removing the final attachment with blank text deletes the message,
returning a tombstone and emitting MessageDeleted. Otherwise the event is MessageEdited.
Every MessageDto carries `hasRemovedAttachments` (default false): once an attachment link is removed from a surviving
message, the flag remains true across subsequent edits, history, replay and server storage cleanup.
For each version, `profileMentions` preserves the original direct profile references from send or edit.
Ranges count UTF-16 code units in `content`, including the leading `@`. Renaming or reassigning a name
does not retarget existing messages. Ambiguous names, roles and `@all` have no profile link. Self references
are allowed independently of `mentionedProfileIds` for notifications. Deletion clears both collections.

```text
EditMessage(request: EditMessageRequest)
```

Arguments: 1: `request` → `EditMessageRequest`.
Result: `EditMessageResult`.

## Heartbeat

Renews presence in one subscribed text channel.

```text
Heartbeat(request: HeartbeatRequest)
```

Arguments: 1: `request` → `HeartbeatRequest`.
Result: no result payload.

## HeartbeatChannels

Renews up to 4096 subscriptions and returns a separate status for each channel.

```text
HeartbeatChannels(channelIds: IReadOnlyList<Guid>)
```

Arguments: 1: `channelIds` → `IReadOnlyList<Guid>`.
Result: `IReadOnlyList<ChannelHeartbeatStatus>`.

## RemoveReaction

Removes a reaction. Positional arguments: channelId, messageId, request.

```text
RemoveReaction(channelId: Guid, messageId: Guid, request: ReactionRequest)
```

Arguments: 1: `channelId` → `Guid`; 2: `messageId` → `Guid`; 3: `request` → `ReactionRequest`.
Result: `ReactionMutationResult`.

## ReportActivity

Reports client activity for AFK rules and returns the AFK state.
The nullable `interactionAgeMilliseconds` measures time since actual input on a monotonic clock.
An idle report or missing age supplies no evidence for active-device notification routing.

```text
ReportActivity(request: ReportActivityRequest)
```

Arguments: 1: `request` → `ReportActivityRequest`.
Result: `AfkStateResponse`.

## SendMessage

Sends a message. Preserve ClientMessageId when retrying after network failure. An acknowledgement does not confirm
delivery or reading.

```text
SendMessage(request: SendMessageRequest)
```

Arguments: 1: `request` → `SendMessageRequest`.
Result: `SendMessageResult`.

## SendQuickNotification

Attempts immediate delivery of a personal notification to one other server member.
Provide either the sender's current voice channel ID for an invitation or a plain-text message.
The result of the command does not disclose delivery or blocking status.

```text
SendQuickNotification(request: QuickNotificationRequest)
```

Arguments: 1: `request` → `QuickNotificationRequest`.
Result: no result payload.

## SetGameActivity

Publishes game activity for this connection. A null activity clears it.

```text
SetGameActivity(request: UpdateGameActivityRequest)
```

Arguments: 1: `request` → `UpdateGameActivityRequest`.
Result: no result payload.

## SubscribeChannel

Subscribes this connection to a readable text channel. Returns the current event boundary; request replay separately
over HTTP.

```text
SubscribeChannel(request: SubscribeChannelRequest)
```

Arguments: 1: `request` → `SubscribeChannelRequest`.
Result: `SubscriptionResult`.

## SubscribeChannels

Subscribes to up to 4096 channels. The whole batch is authorized before subscriptions are added. Duplicate channels are
merged.

```text
SubscribeChannels(requests: IReadOnlyList<SubscribeChannelRequest>)
```

Arguments: 1: `requests` → `IReadOnlyList<SubscribeChannelRequest>`.
Result: `IReadOnlyList<SubscriptionResult>`.

## Typing

Publishes transient typing state. Respect expiresAt; this event is not part of replay.

```text
Typing(request: TypingRequest)
```

Arguments: 1: `request` → `TypingRequest`.
Result: `TypingEvent`.

## UnsubscribeChannel

Removes this connection's subscription to a channel.

```text
UnsubscribeChannel(request: UnsubscribeChannelRequest)
```

Arguments: 1: `request` → `UnsubscribeChannelRequest`.
Result: `SubscriptionResult`.
# Direct-message Hub methods

The dedicated human-only `/hubs/v1/direct-messages` connection uses the ordinary profile bearer. The current inbox is checked again for each call. This connection subscribes to personal delivery and direct-transfer signals.

| Method | Single argument | Result |
| --- | --- | --- |
| `WatchDirectMessages` | `WatchDirectMessagesRequest` | `DirectMessageInboxDto`. Registers the connection for the current inbox. Start HTTP catch-up after registration. |
| `RelayDirectMessageSignal` | `RelayDirectMessageSignalRequest` | Boolean. Forwards an authenticated, opaque Olm message when both inboxes allow the transfer. Signals are transient. |
| `RenewDirectMessagePeerLease` | `DirectMessagePeerLeaseRequest` | Boolean. Verify both current inboxes, presence and blocking before extending the local transfer lease. |
| `ReadDirectInvitation` | `DirectInvitationRequest` | `DirectInvitationNotice`. Only the initiating device and invited inboxes may inspect it. Check before displaying an invitation after reconnect. |
| `RelayDeviceSync` | `DeviceSyncFrame` | Boolean. Only between two distinct authenticated watches of the same human profile on this instance. Never queued, logged or replayed. |

Signals address one inbox. The sender encrypts a distinct invitation for each online destination.
Actions are 0 signal, 1 invite call, 2 offer file, 3 accept, 4 decline, 5 end.
An invitation is claimed atomically by the first eligible recipient. Only this pair can exchange
subsequent negotiation signals. Repeating the same decision is idempotent.
Invitation states are 0 unavailable, 1 ringing, 2 accepted, 3 declined, 4 expired, 5 ended.

Sync frame kinds are 0 request, 1 key confirmation, 2 data, 3 acknowledgement, 4 completion,
5 cancellation. A fresh transfer binds the endpoints, a random transfer ID and signed keys.
Only one part (up to 22,528 encoded characters) may be outstanding per direction. The receiver
authenticates and stores changes before acknowledging. Reconnect starts a new exchange of missing data.
