namespace Rokat.Contracts.Operations;

public sealed record ServerSetupChannelDto(string Name, string Kind);

/// <summary>Defines the channel kinds available during server setup.</summary>
public static class ServerSetupChannelKinds
{
    public const string Text = "text";
    public const string Voice = "voice";
}

public sealed record ServerSetupDraftDto(
    long Revision,
    string Name,
    string? IconPath,
    string? BannerPath,
    IReadOnlyList<ServerSetupChannelDto> Channels,
    bool AfkEnabled,
    bool CreateAdministratorRole,
    bool CreateModeratorRole,
    bool RequirePassword,
    bool PasswordSet,
    string Section,
    NetworkOptionsDto? Network = null);

public sealed record SaveServerSetupDraftRequest(
    long Revision,
    string Name,
    IReadOnlyList<ServerSetupChannelDto> Channels,
    bool AfkEnabled,
    bool CreateAdministratorRole,
    bool CreateModeratorRole,
    bool RequirePassword,
    string? Password,
    string Section,
    NetworkOptionsDto? Network = null)
{
    public override string ToString() => $"{nameof(SaveServerSetupDraftRequest)} {{ Revision = {Revision} }}";
}

public sealed record CompleteServerSetupRequest(long Revision);

public sealed record CompleteServerSetupResponse(ServerInfoResponse ServerInfo, Guid FirstTextChannelId);
