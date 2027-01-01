namespace Rokat.Contracts.Files;

/// <summary>Describes a file attached to a message, without exposing storage paths or credentials.</summary>
public sealed record FileAttachmentDto(
    Guid FileId,
    string FileName,
    long Size,
    string? ContentType = null,
    Guid? AttachmentId = null,
    bool IsUnavailable = false,
    int? PreviewWidth = null,
    int? PreviewHeight = null,
    bool IsAnimated = false);
