namespace Rokat.Contracts.Operations;

public sealed record MetricReadingDto(
    string Name,
    string Source,
    string Unit,
    double? Value,
    DateTimeOffset? ObservedAt,
    string Availability);

public sealed record ServerMetricsSnapshotDto(
    long Sequence,
    Guid InstanceId,
    Guid ProcessInstanceId,
    DateTimeOffset CollectedAt,
    double WindowSeconds,
    IReadOnlyList<MetricReadingDto> Metrics);

public sealed record ServerMetricsCurrentResponse(
    ServerMetricsSnapshotDto? Snapshot,
    int CollectionIntervalSeconds,
    int RetentionDays,
    int MediaInventoryIntervalSeconds,
    int MediaInventoryDeadlineSeconds,
    bool CollectionEnabled);

public sealed record UpdateServerMetricsCollectionRequest(Guid RequestId, bool Enabled);

public sealed record ServerMetricsPageResponse(
    IReadOnlyList<ServerMetricsSnapshotDto> Samples,
    long NextSequence,
    bool HasMore,
    Guid ProcessInstanceId,
    bool ResetRequired);
