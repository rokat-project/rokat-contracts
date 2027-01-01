namespace Rokat.Contracts;

public sealed record MemberModerationNotice(Guid Id, IReadOnlyList<MemberModerationNoticeKind> Actions,
    string? ChannelName = null);

public enum MemberModerationNoticeKind
{
    MicrophoneDisabled = 1,
    MicrophoneEnabled = 2,
    CameraBlocked = 3,
    CameraAllowed = 4,
    ScreenBlocked = 5,
    ScreenAllowed = 6,
    VoiceDisconnected = 7,
    VoiceMoved = 8,
    TimeoutApplied = 9,
    TimeoutLifted = 10,
    ServerKicked = 11,
    ServerBanned = 12,
    ServerBanLifted = 13,
    ProfileRemoved = 14,
    VoiceEntryBlocked = 15,
    VoiceEntryAllowed = 16
}
