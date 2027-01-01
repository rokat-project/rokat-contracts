namespace Rokat.Contracts.Channels;

/// <summary>Identifies the kind of durable channel event.</summary>
public enum ChannelEventType
{
    MessageCreated = 0,
    MessageEdited = 1,
    MessageDeleted = 2,
    ChannelChanged = 3,
    Typing = 5,
    PermissionChanged = 6,
    SubscriptionChanged = 7,
    ReactionAdded = 8,
    ReactionRemoved = 9,
    PollChanged = 10,
    PinsChanged = 11,
    ForumChanged = 12
}

/// <summary>Identifies the kind of persistent channel exposed by the application.</summary>
public enum ChannelType
{
    /// <summary>A channel that stores ordered text messages.</summary>
    Text = 0,

    /// <summary>A channel reserved for persistent voice participation.</summary>
    Voice = 1,

    /// <summary>A structural channel that groups text and voice channels.</summary>
    Category = 2,
    Forum = 3,
    ForumPost = 4
}

/// <summary>Permission bits that can be carried over the HTTP and SignalR boundary.</summary>
[Flags]
public enum ChannelPermission : long
{
    None = 0,
    ViewChannel = 1 << 0,
    ManageMessages = 1 << 1,
    ManageChannels = 1 << 2,
    ActOnAdministration = 1 << 3,
    ManageRoles = 1 << 4,
    ModerateVoice = 1 << 5,
    UseFileStorage = 1 << 6,
    ManageFileStorage = 1 << 7,
    CreatePolls = 1 << 8,
    SendVoiceMessages = 1 << 9,
    ManagePolls = 1 << 10,
    ManagePinnedMessages = 1 << 11,
    AttachFiles = 1 << 12,
    KickMembers = 1 << 13,
    BanMembers = 1 << 14,
    AddReactions = 1 << 15,
    StartStreams = 1 << 16,
    MuteMembers = 1 << 17,
    MoveMembers = 1 << 18,
    OpenAdminPanel = 1 << 19,
    ManageServerSettings = 1 << 20,
    ManageServerAppearance = 1 << 21,
    ManageConnectionLinks = 1 << 22,
    ManageMediaSettings = 1 << 23,
    ManageStorageLimits = 1 << 24,
    ManageDataRetention = 1 << 25,
    ViewDiagnostics = 1 << 26,
    ManageChannel = 1 << 27,
    Connect = 1 << 28,
    Speak = 1 << 29,
    SendMessages = 1 << 30,
    UseMarkdown = 1L << 31,
    CreateTemporaryRooms = 1L << 32,
    CreateForumPosts = 1L << 33,
    SendForumReplies = 1L << 34,
    ReadForumHistory = 1L << 35,
    ManageForumPosts = 1L << 36,

    /// <summary>Manages auto moderation rules, journal access, false-positive reviews and history retention.</summary>
    ManageAutoMod = 1L << 37,
    ModerateMembers = 1L << 39,
    ManageIntegrations = 1L << 40,
    RemoveMembers = 1L << 41
}
