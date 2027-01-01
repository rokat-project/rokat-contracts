using System.Text.Json.Serialization;

namespace Rokat.Contracts.Realtime;

public sealed record HubCommandFailure(
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("requestId")]
    string? RequestId,
    [property: JsonPropertyName("retryAfterSeconds")]
    int? RetryAfterSeconds = null,
    [property: JsonPropertyName("publicExplanation")]
    string? PublicExplanation = null,
    [property: JsonPropertyName("restrictedUntil")]
    DateTimeOffset? RestrictedUntil = null,
    [property: JsonPropertyName("currentVersion")]
    long? CurrentVersion = null);
