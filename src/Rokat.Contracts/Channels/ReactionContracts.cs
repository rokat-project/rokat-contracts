namespace Rokat.Contracts.Channels;

/// <summary>Aggregates one reaction and whether the current user applied it.</summary>
public sealed record ReactionSummaryDto(string Emoji, int Count, bool IsMine);

/// <summary>Describes one durable reaction change without exposing message content.</summary>
public sealed record ReactionEventDto(Guid MessageId, Guid UserId, string Emoji, int Count);

/// <summary>Requests adding or removing one reaction from a message.</summary>
public sealed record ReactionRequest(Guid RequestId, string Emoji, long? ExpectedMessageVersion = null);

/// <summary>Returns the current reaction aggregate after a mutation.</summary>
public sealed record ReactionMutationResult(
    Guid MessageId,
    IReadOnlyList<ReactionSummaryDto> Reactions,
    bool Added,
    long ScopeSequence);
