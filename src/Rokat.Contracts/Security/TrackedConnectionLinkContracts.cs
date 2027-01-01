namespace Rokat.Contracts.Security;

public sealed record CreateConnectionLinkRequest(Guid RequestId, string Name, int? LifetimeHours);

public sealed record RevokeConnectionLinkRequest(Guid RequestId);

public sealed record TrackedConnectionLinkDto(
    Guid Id,
    string Name,
    string Link,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? RevokedAt,
    long Connections,
    bool IsActive);

public sealed record ConnectionLinkPageDto(IReadOnlyList<TrackedConnectionLinkDto> Items, int Page, int TotalCount);
