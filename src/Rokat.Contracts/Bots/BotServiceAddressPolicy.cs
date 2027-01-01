using Rokat.Contracts.Protocol;

namespace Rokat.Contracts.Bots;

/// <summary>Checks public bot origins and endpoint syntax. HTTP endpoints require the Noise transport.</summary>
public static class BotServiceAddressPolicy
{
    public static bool IsSupportedEndpoint(Uri? uri) =>
        uri is { IsAbsoluteUri: true, Scheme: "https" or "http", Port: > 0 } &&
        uri.UserInfo.Length == 0 && uri.Fragment.Length == 0 && ServerAddressPolicy.IsSupportedHost(uri);

    public static bool IsSupportedOrigin(Uri? uri) => ServerAddressPolicy.IsValidHttpOrigin(uri);
}
