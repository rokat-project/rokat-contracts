namespace Rokat.Contracts.Administration;

public sealed record DataStorageSettingsDto(
    int MessageRetentionDays,
    int UserRetentionDays,
    int AvatarRetentionDays,
    int LogRetentionDays,
    int ServiceRetentionDays,
    int MinimumFreeDiskPercent,
    int DeviceHistoryRetentionDays,
    bool SupportsSqliteCompaction,
    bool IsDiskSpaceLow = false,
    int NetworkRetentionDays = 30);

public sealed record UpdateDataStorageSettingsRequest(
    Guid RequestId,
    int MessageRetentionDays,
    int UserRetentionDays,
    int AvatarRetentionDays,
    int LogRetentionDays,
    int ServiceRetentionDays,
    int MinimumFreeDiskPercent,
    int DeviceHistoryRetentionDays,
    int? NetworkRetentionDays = null);

public sealed record CompactSqliteRequest(Guid RequestId);
