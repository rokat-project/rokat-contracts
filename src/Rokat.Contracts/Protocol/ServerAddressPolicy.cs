using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Sockets;

namespace Rokat.Contracts.Protocol;

/// <summary>Validates the public destinations advertised by Rokat. Internal binds and service discovery are separate.</summary>
public static class ServerAddressPolicy
{
    private static readonly string[] LocalDomainSuffixes =
        [".local", ".lan", ".internal", ".home", ".home.arpa", ".localhost", ".localdomain"];

    /// <summary>Parses a user-entered origin. Only the abbreviated form defaults to the installation port.</summary>
    public static bool TryParseOrigin(string? input, [NotNullWhen(true)] out Uri? origin)
    {
        return TryParseOrigin(input, IsSupportedHost, out origin);
    }

    internal static bool TryParseOrigin(string? input, Func<Uri, bool> hostPolicy, [NotNullWhen(true)] out Uri? origin)
    {
        origin = null;
        var value = input?.Trim();
        if (string.IsNullOrEmpty(value)) return false;
        if (value.Contains("://", StringComparison.Ordinal)) return TryParseExplicitOrigin(value, hostPolicy, out origin);
        if (!value.StartsWith('[') && !value.Contains('%') &&
            IPAddress.TryParse(value, out var literal) && literal.AddressFamily == AddressFamily.InterNetworkV6)
            value = $"[{literal}]";
        var authority = value.EndsWith('/') ? value[..^1] : value;
        if (authority.Contains('/')) return false;
        var hasPort = authority.LastIndexOf(':') > authority.LastIndexOf(']');
        return TryParseExplicitOrigin("http://" + authority + (hasPort ? "" : ":5080"), hostPolicy, out origin);
    }

    /// <summary>Requires an explicit HTTP(S) origin as used in invitations, configuration and persistent records.</summary>
    public static bool TryParseExplicitOrigin(string? input, [NotNullWhen(true)] out Uri? origin)
    {
        return TryParseExplicitOrigin(input, IsSupportedHost, out origin);
    }

    internal static bool TryParseExplicitOrigin(string? input, Func<Uri, bool> hostPolicy,
        [NotNullWhen(true)] out Uri? origin)
    {
        origin = null;
        if (string.IsNullOrEmpty(input) || input.Length > 2048 || input.Any(char.IsWhiteSpace) ||
            !Uri.TryCreate(input, UriKind.Absolute, out var uri) || !IsValidHttpOrigin(uri, hostPolicy)) return false;
        origin = new UriBuilder(uri) { Host = uri.IdnHost.TrimEnd('.'), Port = uri.IsDefaultPort ? -1 : uri.Port }.Uri;
        return true;
    }

    /// <summary>Checks a signaling grant using the same strict origin syntax as an application endpoint.</summary>
    public static bool TryParseSignalingOrigin(string? input, bool requireTls, [NotNullWhen(true)] out Uri? origin)
    {
        return TryParseSignalingOrigin(input, requireTls, IsSupportedHost, out origin);
    }

    internal static bool TryParseSignalingOrigin(string? input, bool requireTls, Func<Uri, bool> hostPolicy,
        [NotNullWhen(true)] out Uri? origin)
    {
        origin = null;
        if (string.IsNullOrEmpty(input) || input.Length > 2048) return false;
        var tls = input.StartsWith("wss://", StringComparison.OrdinalIgnoreCase);
        if (!tls && (requireTls || !input.StartsWith("ws://", StringComparison.OrdinalIgnoreCase))) return false;
        if (!TryParseExplicitOrigin((tls ? "https" : "http") + input[(tls ? 3 : 2)..], hostPolicy, out var address))
            return false;
        origin = new UriBuilder(address) { Scheme = tls ? "wss" : "ws", Port = address.Port }.Uri;
        return true;
    }

    /// <summary>Checks the original authority too, before URI path and user-info normalization can hide bad input.</summary>
    public static bool IsValidHttpOrigin([NotNullWhen(true)] Uri? address)
    {
        return IsValidHttpOrigin(address, IsSupportedHost);
    }

    internal static bool IsValidHttpOrigin([NotNullWhen(true)] Uri? address, Func<Uri, bool> hostPolicy)
    {
        if (address is not { IsAbsoluteUri: true, Scheme: "http" or "https", Port: > 0 } ||
            !hostPolicy(address) || address.UserInfo.Length != 0 || address.Query.Length != 0 ||
            address.Fragment.Length != 0 || address.AbsolutePath != "/") return false;
        var text = address.OriginalString.AsSpan();
        var separator = text.IndexOf("://", StringComparison.Ordinal);
        if (separator != address.Scheme.Length) return false;
        var host = text[(separator + 3)..];
        if (host.EndsWith("/")) host = host[..^1];
        return !host.IsEmpty && !host.EndsWith(":") && !host.ContainsAny("/\\@%?#") &&
            !host.ContainsAny(" \t\r\n");
    }

    public static bool IsSupportedHost(Uri address)
    {
        if (!address.IsAbsoluteUri || string.IsNullOrEmpty(address.Host) || address.Port == 0) return false;
        string host;
        try { host = address.IdnHost.TrimEnd('.'); }
        catch (UriFormatException) { return false; }
        if (IPAddress.TryParse(host, out var ip))
            return !host.Contains('%') && IsSupportedAddress(ip);
        return host.Length <= 253 && host.Contains('.') && Uri.CheckHostName(host) == UriHostNameType.Dns &&
               !host.Equals("home.arpa", StringComparison.OrdinalIgnoreCase) &&
               !LocalDomainSuffixes.Any(suffix => host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) &&
               host.Split('.').All(label => label.Length is > 0 and <= 63 && label[0] != '-' && label[^1] != '-' &&
                   label.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'));
    }

    public static async Task<bool> IsSupportedHostAsync(Uri address, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!IsSupportedHost(address)) return false;
        if (IPAddress.TryParse(address.IdnHost, out _)) return true;

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            var addresses = await Dns.GetHostAddressesAsync(address.IdnHost, deadline.Token).ConfigureAwait(false);
            return AreSupportedAddresses(addresses);
        }
        catch (Exception exception) when (exception is SocketException or ArgumentException)
        {
            return false;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }

    public static bool AreSupportedAddresses(IReadOnlyCollection<IPAddress> addresses) =>
        addresses.Count > 0 && addresses.All(IsSupportedAddress);

    public static bool IsSupportedAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        if (IPAddress.IsLoopback(address)) return false;
        var bytes = address.GetAddressBytes();
        if (IsPrivateNetworkAddress(bytes)) return false;
        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            return bytes[0] is not (0 or 127) && bytes[0] < 224 &&
                   !(bytes[0] == 169 && bytes[1] == 254) &&
                   !(bytes[0] == 192 && bytes[1] == 0 && bytes[2] is 0 or 2) &&
                   !(bytes[0] == 192 && bytes[1] == 88 && bytes[2] == 99) &&
                   !(bytes[0] == 198 && bytes[1] is 18 or 19) &&
                   !(bytes[0] == 198 && bytes[1] == 51 && bytes[2] == 100) &&
                   !(bytes[0] == 203 && bytes[1] == 0 && bytes[2] == 113);
        }

        // Exclude transition, special-purpose and documentation prefixes from global unicast.
        return address.AddressFamily == AddressFamily.InterNetworkV6 && (bytes[0] & 0xe0) == 0x20 &&
               !(bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] < 0x02) &&
               !(bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x0d && bytes[3] == 0xb8) &&
               !(bytes[0] == 0x20 && bytes[1] == 0x02) &&
               !(bytes[0] == 0x3f && bytes[1] == 0xff && bytes[2] < 0x10);
    }

    /// <summary>Identifies private IPv4, shared IPv4 and unique-local IPv6 unicast addresses.</summary>
    public static bool IsPrivateNetworkAddress(IPAddress address) =>
        IsPrivateNetworkAddress((address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).GetAddressBytes());

    private static bool IsPrivateNetworkAddress(ReadOnlySpan<byte> bytes) => bytes.Length == 4
        ? bytes[0] == 10 || (bytes[0] == 100 && bytes[1] is >= 64 and <= 127) ||
          (bytes[0] == 172 && bytes[1] is >= 16 and <= 31) || (bytes[0] == 192 && bytes[1] == 168)
        : (bytes[0] & 0xfe) == 0xfc;
}
