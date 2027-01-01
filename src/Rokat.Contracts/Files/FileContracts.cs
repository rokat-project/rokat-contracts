namespace Rokat.Contracts.Files;

/// <summary>Identifies whether an upload is intended for the shared catalog or a channel message.</summary>
public enum FileUploadScope
{
    Catalog = 0,
    MessageAttachment = 1,
    VoiceMessage = 2
}

public sealed record FileUploadPolicyDto(long MaximumFileSizeBytes, long QuotaBytes, long Version)
{
    public const int MaximumAttachmentsPerMessage = 10;
    public const long MaximumMessageAttachmentsBytes = 524_288_000;
}

/// <summary>Requests a resumable upload intent before the binary Tus transfer starts.</summary>
public sealed record CreateFileUploadRequest(
    Guid RequestId,
    FileUploadScope Scope,
    string FileName,
    string? ContentType,
    long ExpectedLength,
    Guid? ChannelId = null,
    string? IdempotencyKey = null);

/// <summary>Returns the opaque upload identity and the binary Tus endpoint.</summary>
public sealed record FileUploadIntentDto(
    Guid UploadId,
    string TusEndpoint,
    DateTimeOffset ExpiresAt,
    long MaximumFileSizeBytes);

/// <summary>Reports resumable upload state without exposing a disk path or Tus secret.</summary>
public sealed record FileUploadStatusDto(
    Guid UploadId,
    long ExpectedLength,
    long? Offset,
    string State,
    DateTimeOffset LastActivityAt,
    DateTimeOffset ExpiresAt,
    Guid? FileId = null,
    string? TusEndpoint = null);

/// <summary>Describes one explicitly published catalog record.</summary>
public sealed record CatalogFileDto(
    Guid CatalogFileId,
    Guid FileId,
    Guid? FolderId,
    string DisplayName,
    string ContentType,
    long Size,
    Guid PublishedByUserId,
    DateTimeOffset PublishedAt,
    long Version,
    int? PreviewWidth = null,
    int? PreviewHeight = null,
    bool IsAnimated = false);

/// <summary>Describes a shared catalog folder and its optimistic version.</summary>
public sealed record FileFolderDto(
    Guid FolderId,
    Guid? ParentFolderId,
    string Name,
    Guid OwnerUserId,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    long Version);

/// <summary>Requests creation of a shared catalog folder.</summary>
public sealed record CreateFileFolderRequest(Guid RequestId, string Name, Guid? ParentFolderId = null);

/// <summary>Requests a folder rename or move with an optimistic version check.</summary>
public sealed record UpdateFileFolderRequest(Guid RequestId, string Name, Guid? ParentFolderId, long ExpectedVersion);

/// <summary>Requests publishing a completed upload into the shared catalog.</summary>
public sealed record PublishCatalogFileRequest(
    Guid RequestId,
    Guid UploadId,
    Guid? FolderId = null,
    string? DisplayName = null);

/// <summary>Requests renaming or moving an existing catalog publication.</summary>
public sealed record UpdateCatalogFileRequest(
    Guid RequestId,
    string? DisplayName,
    Guid? FolderId,
    long ExpectedVersion);

/// <summary>Returns a page of catalog files and folders.</summary>
public sealed record FileCatalogResponse(
    IReadOnlyList<FileFolderDto> Folders,
    IReadOnlyList<CatalogFileDto> Files,
    bool HasMore,
    string? NextCursor);

/// <summary>Requests administrator changes to file limits.</summary>
public sealed record UpdateFileStorageSettingsRequest(
    Guid RequestId,
    long MaximumFileSizeBytes,
    long QuotaBytes,
    long ExpectedVersion);

/// <summary>Reports file storage usage and the active limits to the administrator.</summary>
public sealed record FileStorageUsageDto(
    long MaximumFileSizeBytes,
    long QuotaBytes,
    long UsedBytes,
    long ReservedBytes,
    long AvailableBytes,
    long PreviewBytes,
    long? TotalDiskBytes,
    long? FreeDiskBytes,
    long Version);
