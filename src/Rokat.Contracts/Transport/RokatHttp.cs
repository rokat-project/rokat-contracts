using System.Net;
using System.Net.Sockets;
using Rokat.Contracts.Protocol;

namespace Rokat.Contracts.Transport;

/// <summary>Builds HTTP/1.1 and WebSocket pools with per-connection DNS pinning and mandatory identity checks.</summary>
public static class RokatHttp
{
    private static readonly HttpRequestOptionsKey<ServerIdentity> Observed = new("Rokat.PeerIdentity.V1");

    /// <summary>Verifies each new stream before HTTP sends headers or a body. Keep the trust policy immutable per pool.</summary>
    public static SocketsHttpHandler CreateHandler(Action<Uri, ServerIdentity> verify)
    {
        return CreateHandler(verify, applicationEndpoint: false);
    }

    /// <summary>Builds a trusted application pool, including the explicit LAN policy when enabled.</summary>
    public static SocketsHttpHandler CreateApplicationHandler(Action<Uri, ServerIdentity> verify) =>
        CreateHandler(verify, applicationEndpoint: true);

    /// <summary>Builds a verified Rokat client pool allowing explicit private IPv4 literals without accepting private DNS results.</summary>
    public static SocketsHttpHandler CreateClientApplicationHandler(Action<Uri, ServerIdentity> verify) =>
        CreateHandler(verify, applicationEndpoint: false, clientApplicationEndpoint: true);

    private static SocketsHttpHandler CreateHandler(Action<Uri, ServerIdentity> verify, bool applicationEndpoint, bool clientApplicationEndpoint = false)
    {
        ArgumentNullException.ThrowIfNull(verify);
        var handler = CreatePool(requireHttps: false, applicationEndpoint, clientApplicationEndpoint);
        handler.PlaintextStreamFilter = (context, token) => VerifyAsync(context, verify, applicationEndpoint, clientApplicationEndpoint, token);
        return handler;
    }

    /// <summary>Standard HTTPS clients for infrastructure outside the Rokat handshake, with the same public DNS policy.</summary>
    public static SocketsHttpHandler CreatePublicHandler() => CreatePool(requireHttps: true);

    private static SocketsHttpHandler CreatePool(bool requireHttps, bool applicationEndpoint = false, bool clientApplicationEndpoint = false) => new()
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseProxy = false,
        ConnectTimeout = TimeSpan.FromSeconds(10),
        PooledConnectionLifetime = TimeSpan.FromMinutes(5),
        ConnectCallback = (context, token) => ConnectEndpointAsync(context, requireHttps, applicationEndpoint, clientApplicationEndpoint, token)
    };

    /// <summary>Reads the observed identity on the request that established this stream. Use a fresh pool for discovery.</summary>
    public static ServerIdentity? GetPeer(HttpRequestMessage? request) =>
        request is not null && request.Options.TryGetValue(Observed, out var peer) ? peer : null;

    private static async ValueTask<Stream> VerifyAsync(SocketsHttpPlaintextStreamFilterContext context,
        Action<Uri, ServerIdentity> verify, bool applicationEndpoint, bool clientApplicationEndpoint, CancellationToken cancellationToken)
    {
        var request = context.InitialRequestMessage;
        if (context.NegotiatedHttpVersion != HttpVersion.Version11 || request.RequestUri is null)
            throw new RokatTransportException("SecureProtocolRequired");
        var origin = clientApplicationEndpoint ? RokatTransport.ClientApplicationOrigin(request.RequestUri)
            : applicationEndpoint ? RokatTransport.ApplicationOrigin(request.RequestUri)
            : RokatTransport.Origin(request.RequestUri);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        var verified = await RokatTransport.ConnectAsync(context.PlaintextStream, origin, timeout.Token)
            .ConfigureAwait(false);
        try
        {
            verify(origin, verified.Identity);
            request.Options.Set(Observed, verified.Identity);
            return verified.Stream;
        }
        catch
        {
            await verified.Stream.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private static async ValueTask<Stream> ConnectEndpointAsync(SocketsHttpConnectionContext context, bool requireHttps,
        bool applicationEndpoint, bool clientApplicationEndpoint, CancellationToken cancellationToken)
    {
        var uri = context.InitialRequestMessage.RequestUri;
        var endpoint = context.DnsEndPoint;
        if (uri is null || requireHttps && uri.Scheme != Uri.UriSchemeHttps ||
            !(clientApplicationEndpoint ? ClientApplicationAddressPolicy.IsSupportedHost(uri) :
                applicationEndpoint ? ApplicationAddressPolicy.IsSupportedHost(uri) : ServerAddressPolicy.IsSupportedHost(uri)) ||
            uri.UserInfo.Length != 0 ||
            !endpoint.Host.Equals(uri.IdnHost, StringComparison.OrdinalIgnoreCase) || endpoint.Port != uri.Port)
            throw new RokatTransportException("PublicAddressRequired");

        IPAddress[] addresses;
        if (IPAddress.TryParse(uri.IdnHost, out var literal)) addresses = [literal];
        else
        {
            try { addresses = await Dns.GetHostAddressesAsync(uri.IdnHost, cancellationToken).ConfigureAwait(false); }
            catch (SocketException e) { throw new RokatTransportException("DnsResolutionFailed", e); }
        }
        if (addresses.Length == 0) throw new RokatTransportException("DnsResolutionFailed");
        if (!(clientApplicationEndpoint ? ClientApplicationAddressPolicy.AreSupportedAddresses(uri, addresses) :
                applicationEndpoint ? ApplicationAddressPolicy.AreSupportedAddresses(addresses) :
                ServerAddressPolicy.AreSupportedAddresses(addresses)))
            throw new RokatTransportException("PublicAddressRequired");
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(addresses, endpoint.Port, cancellationToken).ConfigureAwait(false);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
