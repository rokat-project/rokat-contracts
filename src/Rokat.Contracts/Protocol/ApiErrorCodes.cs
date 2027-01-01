namespace Rokat.Contracts.Protocol;

/// <summary>Стабильные коды ошибок публичного API.</summary>
public static class ApiErrorCodes
{
    public const string StorageDiskLow = "StorageDiskLow";
    public const string SQLiteCompactionBusy = "SQLiteCompactionBusy";
    public const string SQLiteCompactionInsufficientSpace = "SQLiteCompactionInsufficientSpace";
    public const string AutoModBlocked = "AutoModBlocked";
    public const string MemberTimedOut = "MemberTimedOut";
    public const string AutoModUnavailable = "AutoModUnavailable";
    public const string AutoModInvalid = "AutoModInvalid";
    public const string AutoModRegexInvalid = "AutoModRegexInvalid";
    public const string AutoModRuleNotFound = "AutoModRuleNotFound";
    public const string AutoModEventNotFound = "AutoModEventNotFound";
    public const string RateLimited = "RateLimited";
    public const string GameActivityRateLimited = "GameActivityRateLimited";
    public const string ServerPasswordRequired = "ServerPasswordRequired";
    public const string InvalidServerPassword = "InvalidServerPassword";
    public const string ConnectionLinkExpired = "ConnectionLinkExpired";
    public const string InvalidProfileCredential = "InvalidProfileCredential";
    public const string SessionExpired = "SessionExpired";
    public const string SessionRevoked = "SessionRevoked";
    public const string Kicked = "Kicked";
    public const string Banned = "Banned";
    public const string Conflict = "Conflict";
    public const string Forbidden = "Forbidden";
    public const string InvalidRequest = "InvalidRequest";
    public const string ChannelNotFound = "ChannelNotFound";
    public const string MessageInvalid = "MessageInvalid";
    public const string MessageNotFound = "MessageNotFound";
    public const string MessageVersionConflict = "MessageVersionConflict";
    public const string InvalidCursor = "InvalidCursor";
    public const string ReadOnlyChannel = "ReadOnlyChannel";
    public const string ArchivedChannel = "ArchivedChannel";
    public const string ChannelTypeInvalid = "ChannelTypeInvalid";
    public const string CategoryNotFound = "CategoryNotFound";
    public const string CategoryHasChildren = "CategoryHasChildren";
    public const string RoleNotFound = "RoleNotFound";
    public const string RoleAssignmentForbidden = "RoleAssignmentForbidden";
    public const string RoleAssignmentInvalid = "RoleAssignmentInvalid";
    public const string OverwriteInvalid = "OverwriteInvalid";
    public const string PermissionRevisionConflict = "PermissionRevisionConflict";
    public const string SubscriptionRequired = "SubscriptionRequired";
    public const string SubscriptionNotFound = "SubscriptionNotFound";
    public const string TypingRateLimited = "TypingRateLimited";
    public const string OperationConflict = "OperationConflict";
    public const string RetentionExpired = "RetentionExpired";
    public const string SnapshotRequired = "SnapshotRequired";
    public const string InternalError = "InternalError";
    public const string VoiceChannelFull = "VoiceChannelFull";
    public const string VoiceRoomLimitReached = "VoiceRoomLimitReached";
    public const string VoicePeerLimitReached = "VoicePeerLimitReached";
    public const string PollClosed = "PollClosed";
    public const string PinLimitReached = "PinLimitReached";
    public const string ForumPostLimitReached = "ForumPostLimitReached";
    public const string MediaUnavailable = "MediaUnavailable";
    public const string WatchTargetUnavailable = "WatchTargetUnavailable";
    public const string AvatarTooLarge = "AvatarTooLarge";
    public const string AvatarTypeUnsupported = "AvatarTypeUnsupported";
    public const string ServerEmojiAnimationTooComplex = "ServerEmojiAnimationTooComplex";
    public const string ServerEmojiProcessingBusy = "ServerEmojiProcessingBusy";
    public const string AvatarNotFound = "AvatarNotFound";
    public const string ProfileVisibilityForbidden = "ProfileVisibilityForbidden";
    public const string FileTooLarge = "FileTooLarge";
    public const string FileQuotaExceeded = "FileQuotaExceeded";
    public const string FileCountExceeded = "FileCountExceeded";
    public const string FileSumExceeded = "FileSumExceeded";
    public const string FileUploadExpired = "FileUploadExpired";
    public const string FileSourceUnavailable = "FileSourceUnavailable";
    public const string FileNotFound = "FileNotFound";
    public const string FolderInvalid = "FolderInvalid";
    public const string FolderNotEmpty = "FolderNotEmpty";
    public const string FolderDepthExceeded = "FolderDepthExceeded";

    /// <summary>Recognizes the public failure vocabulary without accepting arbitrary server exception text.</summary>
    public static bool IsKnown(string? code) => code is StorageDiskLow or SQLiteCompactionBusy or
        SQLiteCompactionInsufficientSpace or AutoModBlocked or MemberTimedOut or AutoModUnavailable or
        AutoModInvalid or AutoModRegexInvalid or AutoModRuleNotFound or AutoModEventNotFound or
        ServerPasswordRequired or InvalidServerPassword or ConnectionLinkExpired or
        InvalidProfileCredential or SessionExpired or SessionRevoked or Kicked or Banned
        or Conflict or Forbidden or
        InvalidRequest or ChannelNotFound or MessageInvalid or MessageNotFound or MessageVersionConflict
        or InvalidCursor or
        ReadOnlyChannel or ArchivedChannel or ChannelTypeInvalid or CategoryNotFound or CategoryHasChildren
        or RoleNotFound or
        RoleAssignmentForbidden or RoleAssignmentInvalid or OverwriteInvalid or PermissionRevisionConflict or
        SubscriptionRequired or SubscriptionNotFound or TypingRateLimited or GameActivityRateLimited or RateLimited
        or OperationConflict or RetentionExpired or
        SnapshotRequired or InternalError or VoiceChannelFull or VoiceRoomLimitReached or VoicePeerLimitReached or
        MediaUnavailable or ForumPostLimitReached
        or WatchTargetUnavailable or AvatarTooLarge or
        AvatarTypeUnsupported or ServerEmojiAnimationTooComplex or ServerEmojiProcessingBusy or
        AvatarNotFound or ProfileVisibilityForbidden or FileTooLarge or
        FileQuotaExceeded or FileCountExceeded or FileSumExceeded or FileUploadExpired or FileSourceUnavailable or
        FileNotFound or FolderInvalid or FolderNotEmpty or FolderDepthExceeded or PollClosed or PinLimitReached;
}
