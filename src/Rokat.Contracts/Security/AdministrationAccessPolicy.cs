using Rokat.Contracts.Channels;

namespace Rokat.Contracts.Security;

/// <summary>Shares the administrator subsection permission rules between server routes and navigation.</summary>
public static class AdministrationAccessPolicy
{
    public static bool CanOpen(string section, ChannelPermission permissions)
    {
        if (!permissions.HasFlag(ChannelPermission.OpenAdminPanel)) return false;
        return section switch
        {
            "overview" => true,
            "channels" or "channelAccess" => permissions.HasFlag(ChannelPermission.ManageChannels),
            "roles" => permissions.HasFlag(ChannelPermission.ManageRoles),
            "bans" => permissions.HasFlag(ChannelPermission.BanMembers),
            "automod" => permissions.HasFlag(ChannelPermission.ManageAutoMod),
            "integrations" => permissions.HasFlag(ChannelPermission.ManageIntegrations),
            "adminParticipants" => (permissions & (MemberPermissions | ChannelPermission.ManageConnectionLinks)) != 0,
            "members" => (permissions & MemberPermissions) != 0,
            "voiceState" => (permissions & (MemberPermissions | ChannelPermission.ManageChannels)) != 0,
            "general" or "security" => permissions.HasFlag(ChannelPermission.ManageServerSettings),
            "appearance" => permissions.HasFlag(ChannelPermission.ManageServerAppearance),
            "connection" => permissions.HasFlag(ChannelPermission.ManageConnectionLinks),
            "media" => permissions.HasFlag(ChannelPermission.ManageMediaSettings),
            "fileLimits" => permissions.HasFlag(ChannelPermission.ManageStorageLimits),
            "dataRetention" => permissions.HasFlag(ChannelPermission.ManageDataRetention),
            "performance" or "diagnostics" or "audit" => permissions.HasFlag(ChannelPermission.ViewDiagnostics),
            _ => false
        };
    }

    public const ChannelPermission MemberPermissions = ChannelPermission.ManageRoles | ChannelPermission.KickMembers |
                                                       ChannelPermission.BanMembers | ChannelPermission.MuteMembers |
                                                       ChannelPermission.MoveMembers | ChannelPermission.ModerateVoice |
                                                       ChannelPermission.ModerateMembers | ChannelPermission.RemoveMembers;
}
