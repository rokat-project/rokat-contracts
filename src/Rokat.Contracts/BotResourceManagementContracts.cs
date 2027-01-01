using System.Text.Json.Serialization;
namespace Rokat.Contracts;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotChannelSettingsRequest(Guid RequestId, long ExpectedVersion, int? MaximumParticipants, int MicrophoneBitrateKbps = 64);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BotChannelOverwriteRequest(Guid RequestId, Guid RoleId, long Allow, long Deny, long ExpectedVersion = 0, bool Delete = false);
