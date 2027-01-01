namespace Rokat.Contracts.Realtime;

public sealed record AutoModChangedNotice(Guid EventId, string Kind, Guid? RelatedId, Guid UserId,
    Guid ScopeId, long Sequence, long Version);
