using System.Text.Json.Serialization;

namespace Rokat.Contracts.Operations;

/// <summary>Current editable server-wide limits and live capacity information.</summary>
public sealed record AdminRuntimeSettingsDto(
    long Version,
    int MaximumVoiceParticipantsPerRoom,
    int VoiceRoomCapacity,
    int MaximumActiveVoiceRooms,
    int MaximumActiveVoicePeers,
    int ActiveVoiceRooms,
    int ActiveVoicePeers,
    int MaximumActiveForumTopics,
    string DefaultBotTimeZone,
    bool IncomingWebhooksEnabled,
    string? IncomingWebhookOrigin,
    [property: JsonRequired] int VoiceRoomsCapacity = 128,
    [property: JsonRequired] int VoicePeersCapacity = 512);

/// <summary>Updates server-wide admission limits and the default timezone used for bot requests.</summary>
public sealed record UpdateAdminRuntimeSettingsRequest(
    Guid RequestId,
    long ExpectedVersion,
    int MaximumVoiceParticipantsPerRoom,
    int MaximumActiveVoiceRooms,
    int MaximumActiveVoicePeers,
    int MaximumActiveForumTopics,
    string DefaultBotTimeZone);

public sealed record AdminLogEntryDto(long Sequence, DateTimeOffset Timestamp, string Level, string Message,
    AdminLogDiagnosticDto? Diagnostic = null);

public sealed record AdminLogDiagnosticDto(string? Operation, string? FailureCode, string? ErrorType, string? RequestId);

public sealed record AdminLogsResponse(
    Guid StreamId,
    IReadOnlyList<AdminLogEntryDto> Items,
    long LastSequence,
    bool ResetRequired);

public sealed record AdminStorageCategoryDto(string Id, long Count, long Bytes);

public sealed record AdminStorageFileDto(
    Guid Id,
    string Name,
    string Category,
    long Size,
    string? OwnerName,
    string? ContextName,
    DateTimeOffset? CreatedAt);

public sealed record AdminStoragePageDto(
    IReadOnlyList<AdminStorageCategoryDto> Categories,
    IReadOnlyList<AdminStorageFileDto> Items,
    long Total,
    int Page,
    int PageSize);
