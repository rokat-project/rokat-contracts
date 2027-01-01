# AppHub events

The human-only `/hubs/v1/direct-messages` connection has addressed events.

| Event | Single argument | Meaning |
| --- | --- | --- |
| `DirectMessagesChanged` | `DirectMessagesChangedNotice` | Wake the inbox/receipt catch-up. Only the block owner's sessions receive an optional `blockPeerId` to refresh that peer's block state. The event can be coalesced or lost. |
| `DirectMessageSignal` | `DirectMessageSignalNotice` | Transient Olm envelope for one active inbox. The client validates its context before acting. |
| `DirectInvitationChanged` | `DirectInvitationNotice` | Transient decision or expiry for the participants of the invitation. |
| `DeviceSync` | `DeviceSyncFrame` | Live, authenticated transfer between devices of one profile. No replay. |

Normative positional signatures for `/hubs/v1/app`. JSON uses camelCase and numeric enums.
Schemas are in [signalr-schemas.json](signalr-schemas.json), under `$defs` by the exact type name.
Shared DTO and enum definitions refer to [openapi.yaml](openapi.yaml). Type names below are schema keys, not CLR
requirements.

## BotProposalsChanged

`BotProposalsChanged()` has no arguments. After a pending bot manifest is created,
replaced, approved or withdrawn, or its installation is removed, the server wakes
active human sessions with both `OpenAdminPanel` and `ManageIntegrations`.
Updates that leave the pending set unchanged require no notification.

The event may be coalesced or missed. On connection, reconnection, gaining access
and receiving the event, fetch `GET /api/v1/admin/integrations` with the profile
session. The [installation list](../bot/bots.yaml) is authoritative. Deduplicate
pending requests by installation ID and `proposedManifestHash` within each server
profile. Opening a request never grants permissions.

## BotInteractionChanged

`BotInteractionChanged({interactionId: UUID})` invalidates a known interaction for
its initiating profile only. Fetch addressed state with the human bearer. This
is not a private-history feed; transient results remain connection-scoped memory.
Clients refresh known pending interactions with bounded lifetime when events are
lost. Bot clients use `StreamUpdates` on `/hubs/v1/bots`. The [Bot API schema](../bot/bots.yaml) defines the update payloads.

## AfkSettingsChanged

Automatic AFK-room settings changed.

```text
AfkSettingsChanged(settings: AfkSettingsDto)
```

Arguments: 1: `settings` → `AfkSettingsDto`.

## ProfileSettingsChanged

Only the profile's live connections receive these hints. Merge reading by maximum message sequence.
For activity or mode changes, apply the addressed routing snapshot to the matching device.
Use increasing revisions within a server connection. A null active device permits fallback to all eligible devices.
Refresh the server's routing when a snapshot is unavailable.
Fetch the current positions and mute settings on reconnect. No direct-message history is carried here.

```text
ProfileSettingsChanged(notice: ProfileSettingsChangedNotice)
```

Arguments: 1: `notice` → `ProfileSettingsChangedNotice`.

## ChannelEvent

A durable application event. Track eventId, scopeId and scopeSequence; recover gaps over HTTP.
For live messages the optional `notificationTarget` records the routing decision at dispatch.
An inactive device still receives and applies the event. Local mutes and visibility rules remain in force.

```text
ChannelEvent(event: ChannelEventDto)
```

Arguments: 1: `event` → `ChannelEventDto`.

## ChannelParticipantsChanged

Text-channel participant lease updates. Merge these updates instead of replacing the entire participant snapshot.

```text
ChannelParticipantsChanged(notice: ChannelParticipantsChanged)
```

Arguments: 1: `notice` → `ChannelParticipantsChanged`.

## GameActivityChanged

A member's game activity changed.

```text
GameActivityChanged(notification: GameActivityChanged)
```

Arguments: 1: `notification` → `GameActivityChanged`.

## MediaQualityChanged

The server media quality policy changed.

```text
MediaQualityChanged(policy: ServerMediaQualityDto)
```

Arguments: 1: `policy` → `ServerMediaQualityDto`.

## MemberPresenceChanged

A member's online status changed.

```text
MemberPresenceChanged(notification: MemberPresenceChanged)
```

Arguments: 1: `notification` → `MemberPresenceChanged`.

## ProfileChanged

A visible profile or its appearance changed.

```text
ProfileChanged(notification: ProfileChanged)
```

Arguments: 1: `notification` → `ProfileChanged`.

## QuickNotificationReceived

One transient personal notification addressed to the recipient's connected profile sessions.
Voice invitations carry a channel ID and name. Personal text notifications carry a message.
The event has no replay or catch-up.

```text
QuickNotificationReceived(notification: QuickNotificationReceived)
```

Arguments: 1: `notification` → `QuickNotificationReceived`.

## MemberModerationNoticeReceived

The server attempts live delivery to the affected human profile's connected sessions after a moderation change is committed. A notice identifies the effective actions caused by the command and may include the voice channel name, or the destination name for a move. It excludes private moderation notes. Clients handle a notice ID at most once per connection context. Notices are outside event replay and recovery snapshots.

```text
MemberModerationNoticeReceived(notice: MemberModerationNotice)
```

Arguments: 1: `notice` → `MemberModerationNotice`.

## ServerInfoChanged

Updated public server information and appearance.

```text
ServerInfoChanged(serverInfo: ServerInfoResponse)
```

Arguments: 1: `serverInfo` → `ServerInfoResponse`.

## Typing

Publishes transient typing state. Respect expiresAt; this event is not part of replay.

```text
Typing(event: TypingEvent)
```

Arguments: 1: `event` → `TypingEvent`.

## VoicePresenceChanged

Carries the complete public presence snapshot for one readable voice channel. Its
epoch identifies the server process and its revision orders snapshots within that
epoch. The receiver can recover the baseline through the voice presence HTTP API.

```text
VoicePresenceChanged(notification: VoicePresenceChanged)
```

Arguments: 1: `notification` → `VoicePresenceChanged`.

## Automoderation notifications

`AutoModSettingsChanged` carries `AutoModSettingsDto` (`enabled`, `version`) to
connected profile sessions when the server setting changes. The HTTP bootstrap
contains the initial and reconnect state. Ignore settings older than the latest version.

`AutoModChanged` carries `{ eventId, kind, relatedId, userId, scopeId, sequence, version }`.
`kind` is `Rules` or `Event`; `relatedId` identifies a journal event for `Event`.
The envelope contains no submitted text, matching fragment or private rule configuration.
Only current sessions with `ManageAutoMod` receive it.
Deduplicate by `eventId`, then refresh the authorized HTTP rule or journal projection.
These invalidations use their delivery timestamp ticks as `sequence` and do not share
the channel replay cursor. On reconnect reload current moderation state over HTTP.

`MemberTimeoutChanged` carries `MemberTimeoutDto`: `userId`, nullable UTC `expiresAt`,
nullable `reason` and `source`, and `version`. A null `expiresAt` means no active timeout.
It is sent to the affected profile and current sessions with `ModerateMembers`.
Expiry is enforced by server time immediately; clients refresh current state after reconnect.

Content publication and edit failures can return `AutoModBlocked`, `MemberTimedOut`
or `AutoModUnavailable` through the existing command failure envelope. Optional
`publicExplanation`, `restrictedUntil` and `currentVersion` provide safe UI details.
They never expose regex, hidden source content or exemptions. An automatic timeout also
rejects its triggering publication. Preserve the draft; an unchanged retry uses the same
request ID, while corrected content requires a new request ID.

Server-generated alert messages have `MessageKind = 3` (`AutoModAlert`) and an optional
`autoModEventId`. Their body contains only safe metadata; fetch journal details through
the individually authorized HTTP endpoint. Normal channel events/outbox deliver these cards.

