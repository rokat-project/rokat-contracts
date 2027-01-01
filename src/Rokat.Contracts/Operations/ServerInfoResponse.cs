using System.Text.Json.Serialization;
using Rokat.Contracts.Bots;
using Rokat.Contracts.Media;
using Rokat.Contracts.Security;

namespace Rokat.Contracts.Operations;

public sealed record ServerInfoResponse(
    Guid InstanceId,
    string Name,
    [property: JsonNumberHandling(JsonNumberHandling.Strict)] int ProtocolVersion,
    bool PasswordRequired,
    IReadOnlyList<string> Capabilities,
    string? Description = null,
    string? IconUrl = null,
    int? OnlineCount = null,
    string? Version = null,
    string? Rules = null,
    string? BannerUrl = null,
    ServerMediaQualityDto? MediaQuality = null,
    string? CoverUrl = null,
    ProfileCropDto? CoverCrop = null,
    string? CoverColor = null,
    int? MemberCount = null,
    int? BotSchemaVersion = null,
    IReadOnlyList<string>? BotFeatures = null,
    BotLimitsDto? BotLimits = null,
    IReadOnlyList<int>? BotApiVersions = null,
    bool SetupRequired = false,
    NetworkCapabilitiesDto? Network = null,
    [property: JsonRequired] int VoiceRoomCapacity = 16,
    [property: JsonRequired] int MaximumVoiceParticipantsPerRoom = 16,
    [property: JsonRequired] bool IncomingWebhooksEnabled = false)
{
    /// <summary>Verified channel identity. Never read a trust assertion from the HTTP response body.</summary>
    [JsonIgnore]
    public string? IdentityKey { get; init; }
}
