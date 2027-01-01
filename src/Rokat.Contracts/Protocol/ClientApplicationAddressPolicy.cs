using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Sockets;

namespace Rokat.Contracts.Protocol;

/// <summary>Allows user-selected Rokat connections to canonical private IPv4 literals as well as public origins.
/// DNS destinations and public discovery retain the strict public policy.</summary>
public static class ClientApplicationAddressPolicy
{
    private static readonly LanDebugSubnet[] PrivateNetworks =
        [LanDebugSubnet.Parse("10.0.0.0/8")!, LanDebugSubnet.Parse("172.16.0.0/12")!, LanDebugSubnet.Parse("192.168.0.0/16")!];

    public static bool TryParseOrigin(string? input, [NotNullWhen(true)] out Uri? origin) =>
        ServerAddressPolicy.TryParseOrigin(input, IsSupportedHost, out origin);

    public static bool TryParseExplicitOrigin(string? input, [NotNullWhen(true)] out Uri? origin) =>
        ServerAddressPolicy.TryParseExplicitOrigin(input, IsSupportedHost, out origin);

    public static bool TryParseSignalingOrigin(string? input, bool requireTls, [NotNullWhen(true)] out Uri? origin) =>
        ServerAddressPolicy.TryParseSignalingOrigin(input, requireTls, IsSupportedHost, out origin);

    public static bool IsValidHttpOrigin([NotNullWhen(true)] Uri? address) =>
        ServerAddressPolicy.IsValidHttpOrigin(address, IsSupportedHost);

    public static bool IsLanAddress(IPAddress address) =>
        address.AddressFamily == AddressFamily.InterNetwork && PrivateNetworks.Any(subnet => subnet.Contains(address));

    public static bool IsLanHost(Uri address) => PrivateNetworks.Any(subnet => subnet.AllowsHost(address));

    public static bool IsSupportedHost(Uri address) => IsLanHost(address) || ServerAddressPolicy.IsSupportedHost(address);

    public static Task<bool> IsSupportedHostAsync(Uri address, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return IsLanHost(address) ? Task.FromResult(true) : ServerAddressPolicy.IsSupportedHostAsync(address, cancellationToken);
    }

    /// <summary>Only the exact private literal selected by the caller may be dialed. A DNS name may never yield private addresses.</summary>
    public static bool AreSupportedAddresses(Uri address, IReadOnlyCollection<IPAddress> addresses) =>
        IsLanHost(address)
            ? addresses.Count > 0 && IPAddress.TryParse(address.Host, out var literal) && addresses.All(ip => ip.Equals(literal))
            : ServerAddressPolicy.AreSupportedAddresses(addresses);
}
