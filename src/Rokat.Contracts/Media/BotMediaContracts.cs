namespace Rokat.Contracts.Media;

public sealed record BotMediaSessionGrantDto(
    MediaSessionGrantResponse Grant,
    IReadOnlyList<string> ReceiveSources,
    long AuthorizationGeneration);

public sealed record BotMediaSessionStatusDto(
    MediaSessionStatusResponse Session,
    IReadOnlyList<string> ReceiveSources,
    string RevocationState);


