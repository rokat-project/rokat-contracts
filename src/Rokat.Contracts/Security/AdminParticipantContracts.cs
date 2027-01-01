using System.Text.Json.Serialization;

namespace Rokat.Contracts.Security;

/// <summary>One human profile and its first admission source as visible to the requesting administrator.</summary>
public sealed record AdminParticipantDto(
    Guid UserId,
    string DisplayName,
    bool HasAvatar,
    long AvatarVersion,
    ProfileCropDto? AvatarCrop,
    DateTimeOffset? JoinedAt,
    bool JoinSourceKnown,
    Guid? JoinLinkId)
{
    /// <summary>Shows the highest published role when the reader may manage role assignments.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public MemberRoleDto? HighestRole { get; init; }
}

/// <summary>One page of server participants matching the requested search.</summary>
public sealed record AdminParticipantPageDto(
    IReadOnlyList<AdminParticipantDto> Items,
    int Page,
    int TotalCount,
    bool CanViewJoinSource);
