using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace Rokat.Contracts.Protocol;

/// <summary>Restricts Rokat application connections to public origins or one explicitly configured development LAN.
/// Infrastructure, third-party destinations and public discovery must continue using ServerAddressPolicy.</summary>
public static class ApplicationAddressPolicy
{
    public const string LanDebugVariable = "ROKAT_LAN_DEBUG_CIDR";

    // Immutable in this process. Existing pools cannot acquire different destination permissions mid-session.
    private static readonly string? Configuration = Environment.GetEnvironmentVariable(LanDebugVariable);
    private static readonly LanDebugSubnet? Subnet = LanDebugSubnet.Parse(Configuration);

    public static bool LanDebugConfigured => !string.IsNullOrEmpty(Configuration);
    public static bool LanDebugEnabled => Subnet is not null;

    public static bool TryParseOrigin(string? input, [NotNullWhen(true)] out Uri? origin) =>
        ServerAddressPolicy.TryParseOrigin(input, IsSupportedHost, out origin);

    public static bool TryParseExplicitOrigin(string? input, [NotNullWhen(true)] out Uri? origin) =>
        ServerAddressPolicy.TryParseExplicitOrigin(input, IsSupportedHost, out origin);

    public static bool TryParseSignalingOrigin(string? input, bool requireTls, [NotNullWhen(true)] out Uri? origin) =>
        ServerAddressPolicy.TryParseSignalingOrigin(input, requireTls, IsSupportedHost, out origin);

    public static bool IsValidHttpOrigin([NotNullWhen(true)] Uri? address) =>
        ServerAddressPolicy.IsValidHttpOrigin(address, IsSupportedHost);

    public static bool IsSupportedHost(Uri address) => LanDebugConfigured
        ? Subnet is { } subnet && subnet.AllowsHost(address)
        : ServerAddressPolicy.IsSupportedHost(address);

    public static Task<bool> IsSupportedHostAsync(Uri address, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return LanDebugConfigured
            ? Task.FromResult(IsSupportedHost(address))
            : ServerAddressPolicy.IsSupportedHostAsync(address, cancellationToken);
    }

    public static bool IsLanDebugAddress(IPAddress address) => Subnet?.Contains(address) == true;

    public static bool IsSupportedAddress(IPAddress address) => LanDebugConfigured
        ? IsLanDebugAddress(address)
        : ServerAddressPolicy.IsSupportedAddress(address);

    public static bool AreSupportedAddresses(IReadOnlyCollection<IPAddress> addresses) =>
        LanDebugConfigured ? addresses.Count > 0 && addresses.All(IsLanDebugAddress)
            : ServerAddressPolicy.AreSupportedAddresses(addresses);
}

/// <summary>Parses a canonical, entirely RFC1918 IPv4 network with at least two usable hosts.</summary>
internal sealed record LanDebugSubnet(uint Network, uint Broadcast)
{
    internal static LanDebugSubnet? Parse(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        var parts = value.Split('/');
        if (parts.Length != 2 || !TryCanonicalIPv4(parts[0], out var network) ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var prefix) ||
            parts[1] != prefix.ToString(CultureInfo.InvariantCulture) || prefix is < 8 or > 30)
            return null;
        var mask = uint.MaxValue << (32 - prefix);
        if ((network & mask) != network) return null;
        var broadcast = network | ~mask;
        if (!(network >= 0x0a000000 && broadcast <= 0x0affffff ||
              network >= 0xac100000 && broadcast <= 0xac1fffff ||
              network >= 0xc0a80000 && broadcast <= 0xc0a8ffff))
            return null;
        return new LanDebugSubnet(network, broadcast);
    }

    internal bool Contains(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        if (address.AddressFamily != AddressFamily.InterNetwork) return false;
        var number = BinaryPrimitives.ReadUInt32BigEndian(address.GetAddressBytes());
        return number > Network && number < Broadcast;
    }

    internal bool AllowsHost(Uri address)
    {
        if (!address.IsAbsoluteUri || address.HostNameType != UriHostNameType.IPv4 || address.Port == 0 ||
            !IPAddress.TryParse(address.Host, out var ip) || !Contains(ip)) return false;
        // Uri canonicalizes shortened, octal and hexadecimal address forms. Admit a literal only if
        // the input authority used the same canonical spelling as the socket destination.
        var original = address.OriginalString.AsSpan();
        var separator = original.IndexOf("://", StringComparison.Ordinal);
        if (separator < 0) return false;
        var authority = original[(separator + 3)..];
        var end = authority.IndexOfAny('/', '?', '#');
        if (end >= 0) authority = authority[..end];
        var colon = authority.IndexOf(':');
        var literal = colon < 0 ? authority : authority[..colon];
        return literal.SequenceEqual(ip.ToString());
    }

    private static bool TryCanonicalIPv4(string value, out uint network)
    {
        network = 0;
        if (!IPAddress.TryParse(value, out var address) || address.AddressFamily != AddressFamily.InterNetwork ||
            value != address.ToString()) return false;
        network = BinaryPrimitives.ReadUInt32BigEndian(address.GetAddressBytes());
        return true;
    }
}
