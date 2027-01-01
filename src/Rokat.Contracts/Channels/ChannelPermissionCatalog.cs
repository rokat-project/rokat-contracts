namespace Rokat.Contracts.Channels;

/// <summary>Lists role rules editable from channel settings in their display order.</summary>
public static class ChannelPermissionCatalog
{
    private static readonly IReadOnlyList<ChannelPermission> TextPermissions = Array.AsReadOnly(
    [
        ChannelPermission.ViewChannel, ChannelPermission.ManageChannel,
        ChannelPermission.SendMessages, ChannelPermission.UseMarkdown, ChannelPermission.AttachFiles,
        ChannelPermission.AddReactions,
        ChannelPermission.SendVoiceMessages, ChannelPermission.CreatePolls
    ]);

    private static readonly IReadOnlyList<ChannelPermission> VoicePermissions = Array.AsReadOnly(
    [
        ChannelPermission.ViewChannel, ChannelPermission.ManageChannel,
        ChannelPermission.Connect, ChannelPermission.Speak, ChannelPermission.StartStreams
    ]);

    private static readonly IReadOnlyList<ChannelPermission> ForumPermissions = Array.AsReadOnly(
    [
        ChannelPermission.ViewChannel, ChannelPermission.ManageChannel,
        ChannelPermission.ReadForumHistory, ChannelPermission.CreateForumPosts, ChannelPermission.SendForumReplies,
        ChannelPermission.ManageForumPosts, ChannelPermission.ManageMessages, ChannelPermission.UseMarkdown,
        ChannelPermission.AttachFiles, ChannelPermission.AddReactions, ChannelPermission.SendVoiceMessages,
        ChannelPermission.CreatePolls
    ]);

    private static readonly IReadOnlyList<ChannelPermission> CategoryPermissions = Array.AsReadOnly(
    [
        ChannelPermission.ViewChannel, ChannelPermission.ManageChannel, ChannelPermission.Connect,
        ChannelPermission.Speak, ChannelPermission.StartStreams, ChannelPermission.SendMessages,
        ChannelPermission.UseMarkdown, ChannelPermission.AttachFiles, ChannelPermission.AddReactions,
        ChannelPermission.SendVoiceMessages,
        ChannelPermission.CreatePolls, ChannelPermission.ReadForumHistory, ChannelPermission.CreateForumPosts,
        ChannelPermission.SendForumReplies, ChannelPermission.ManageForumPosts
    ]);

    public static IReadOnlyList<ChannelPermission> ForChannel(ChannelType type) => type switch
    {
        ChannelType.Text => TextPermissions,
        ChannelType.Voice => VoicePermissions,
        ChannelType.Forum or ChannelType.ForumPost => ForumPermissions,
        _ => CategoryPermissions
    };

    public const ChannelPermission ChannelOnlyPermissions = ChannelPermission.ManageChannel |
                                                            ChannelPermission.Connect | ChannelPermission.Speak |
                                                            ChannelPermission.SendMessages |
                                                            ChannelPermission.CreateForumPosts |
                                                            ChannelPermission.SendForumReplies |
                                                            ChannelPermission.ReadForumHistory |
                                                            ChannelPermission.ManageForumPosts;
}
