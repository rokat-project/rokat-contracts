namespace Rokat.Contracts.Channels;

/// <summary>Identifies protected server roles consistently in client presentation.</summary>
public static class BuiltInRoleIds
{
    public static readonly Guid Everyone = new("00000000-0000-0000-0000-000000000001");
    public static readonly Guid Creator = new("00000000-0000-0000-0000-000000000003");
}
