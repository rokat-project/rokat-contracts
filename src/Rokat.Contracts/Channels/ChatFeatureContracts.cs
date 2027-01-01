namespace Rokat.Contracts.Channels;

public enum MessageKind
{
    Text = 0,
    Poll = 1,
    Voice = 2,
    AutoModAlert = 3
}

public enum PollResultsVisibility
{
    Immediately = 0,
    AfterVoting = 1,
    AfterClosing = 2
}

public enum PollCloseReason
{
    Manual = 0,
    Deadline = 1
}

public sealed record PollInput(
    string Question,
    IReadOnlyList<string> Options,
    bool AllowsMultipleAnswers = false,
    bool IsAnonymous = false,
    bool AllowsVoteChange = true,
    bool AllowsVoteWithdrawal = true,
    PollResultsVisibility ResultsVisibility = PollResultsVisibility.Immediately,
    DateTimeOffset? ClosesAt = null,
    int? DurationSeconds = null);

public sealed record CreatePollRequest(
    Guid RequestId,
    Guid ChannelId,
    Guid ClientMessageId,
    PollInput Poll,
    Guid? ReplyToMessageId = null);

public sealed record PollOptionDto(
    Guid OptionId,
    string Text,
    int Position,
    int? VoteCount = null,
    double? Percentage = null);

public sealed record PollDto(
    Guid MessageId,
    string Question,
    IReadOnlyList<PollOptionDto> Options,
    bool AllowsMultipleAnswers,
    bool IsAnonymous,
    bool AllowsVoteChange,
    bool AllowsVoteWithdrawal,
    PollResultsVisibility ResultsVisibility,
    DateTimeOffset? ClosesAt,
    DateTimeOffset? ClosedAt,
    PollCloseReason? CloseReason,
    Guid? ClosedByUserId,
    long Version,
    long MyBallotVersion,
    IReadOnlyList<Guid> MyOptionIds,
    bool CanViewResults,
    int? ParticipantCount,
    DateTimeOffset ServerTime);

public sealed record VotePollRequest(Guid RequestId, IReadOnlyList<Guid> OptionIds, long ExpectedBallotVersion);

public sealed record ClosePollRequest(Guid RequestId);

public sealed record PollVoterDto(Guid UserId, string DisplayName, long AvatarVersion);

public sealed record PollVotersResponse(IReadOnlyList<PollVoterDto> Voters, bool HasMore, int? NextOffset);

public sealed record PinnedMessageDto(
    MessageDto Message,
    Guid PinnedByUserId,
    string PinnedByDisplayName,
    DateTimeOffset PinnedAt);

public sealed record PinnedMessagesResponse(IReadOnlyList<PinnedMessageDto> Messages, int Limit = 10);

public sealed record SetMessagePinRequest(Guid RequestId, bool IsPinned);

public sealed record VoiceMessageInput(int DurationMilliseconds);

public sealed record VoiceMessageDto(int DurationMilliseconds);
