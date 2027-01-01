namespace Rokat.Contracts.Security;

public sealed record MessageCleanupRequest(Guid RequestId, int OlderThanDays, DateTimeOffset? Cutoff = null);

public sealed record MessageCleanupResponse(long DeletedMessages, long DeletedAttachments, DateTimeOffset Cutoff,
    bool HasMore);
