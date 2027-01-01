using System.Text.Json.Serialization;
using Rokat.Contracts.Files;

namespace Rokat.Contracts;

public enum ServerNewsKind
{
    ChannelPost = 6
}

public sealed record ServerNewsDto(
    long Id,
    ServerNewsKind Kind,
    DateTimeOffset PublishedAtUtc,
    Guid ChannelId,
    Guid MessageId,
    string ChannelName,
    string? AuthorName,
    string Body,
    IReadOnlyList<FileAttachmentDto>? Attachments = null);

public sealed record ServerNewsPageDto(IReadOnlyList<ServerNewsDto> Items, long? NextBefore);

public sealed record ChannelAnnouncementSettingsDto([property: JsonRequired] bool IsAnnouncement);

public sealed record ChannelAnnouncementResultDto(bool IsAnnouncement, long Version);
