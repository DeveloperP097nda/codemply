using System.Net;
using System.Net.Sockets;

namespace Codemply.Api.Services.Llm;

public record EndpointCheck(bool Allowed, string? Problem, string? Normalised);

public static class LocalEndpoint
{
    public static EndpointCheck Validate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return new EndpointCheck(false, "Enter the address your local server listens on.", null);
        }

        if (!Uri.TryCreate(raw.Trim(), UriKind.Absolute, out var uri))
        {
            return new EndpointCheck(false, "That is not a valid address.", null);
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            return new EndpointCheck(false, "The address must start with http or https.", null);
        }

        if (!IsPrivate(uri.DnsSafeHost))
        {
            return new EndpointCheck(
                false,
                "Only addresses on your own machine or local network are allowed here. Use a "
                + "hosted provider for anything on the public internet.",
                null);
        }

        var normalised = uri.GetLeftPart(UriPartial.Path).TrimEnd('/');

        return new EndpointCheck(true, null, normalised);
    }

    private static bool IsPrivate(string host)
    {
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase) ||
            host.Equals("host.docker.internal", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!IPAddress.TryParse(host, out var address))
        {
            return false;
        }

        if (IPAddress.IsLoopback(address))
        {
            return true;
        }

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (address.IsIPv6LinkLocal)
            {
                return false;
            }

            var bytes = address.GetAddressBytes();

            return (bytes[0] & 0xFE) == 0xFC;
        }

        var octets = address.GetAddressBytes();

        return octets[0] switch
        {
            10 => true,
            127 => true,
            172 when octets[1] >= 16 && octets[1] <= 31 => true,
            192 when octets[1] == 168 => true,
            _ => false,
        };
    }
}
