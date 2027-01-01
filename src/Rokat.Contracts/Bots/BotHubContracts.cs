using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rokat.Contracts.Bots;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotUpdateSubscriptionRequest(string? Cursor = null);
public sealed record BotUpdateDeliveryDto(Guid DeliveryId, BotUpdatePageDto Page, BotMeDto? Profile = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotUpdateAcknowledgement(Guid DeliveryId);

/// <summary>Reuses the closed JSON command surface over the authenticated bot connection.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotHubRequest(string Method, string Path, JsonElement? Body = null);
public sealed record BotHubResponse(int StatusCode, JsonElement? Body = null, int RetryAfterSeconds = 0);
