using System.Net;
using System.Net.Sockets;

namespace FormPlatform.Integration.Infrastructure.Services;

internal static class PublicHttpsHandlerFactory
{
	public static SocketsHttpHandler Create()
	{
		return new SocketsHttpHandler
		{
			AllowAutoRedirect = false,
			UseProxy = false,
			ConnectTimeout = TimeSpan.FromSeconds(3),
			ConnectCallback = ConnectToPublicAddressAsync
		};
	}

	private static async ValueTask<Stream> ConnectToPublicAddressAsync(
		SocketsHttpConnectionContext context,
		CancellationToken cancellationToken)
	{
		var addresses = await Dns.GetHostAddressesAsync(
			context.DnsEndPoint.Host,
			cancellationToken);
		if (addresses.Length == 0 || addresses.Any(IsNonPublicAddress) == true)
		{
			throw new HttpRequestException("The trusted key endpoint resolved to a non-public IP address.");
		}

		Exception? connectionError = null;
		foreach (var address in addresses)
		{
			var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
			try
			{
				await socket.ConnectAsync(
					new IPEndPoint(address, context.DnsEndPoint.Port),
					cancellationToken);
				return new NetworkStream(socket, ownsSocket: true);
			}
			catch (Exception exception) when (
				exception is SocketException
					or OperationCanceledException)
			{
				socket.Dispose();
				connectionError = exception;
				if (exception is OperationCanceledException)
				{
					throw;
				}
			}
		}

		throw new HttpRequestException(
			"A connection to the trusted key endpoint could not be established.",
			connectionError);
	}

	private static bool IsNonPublicAddress(IPAddress address)
	{
		if (address.IsIPv4MappedToIPv6 == true)
		{
			address = address.MapToIPv4();
		}

		if (address.AddressFamily == AddressFamily.InterNetworkV6)
		{
			var bytes = address.GetAddressBytes();
			var isGlobalUnicast = (bytes[0] & 0xE0) == 0x20;
			var isDocumentationRange = bytes[0] == 0x20
				&& bytes[1] == 0x01
				&& bytes[2] == 0x0D
				&& bytes[3] == 0xB8;
			var isSpecialPurposeRange = bytes[0] == 0x20
				&& bytes[1] == 0x01
				&& bytes[2] <= 0x01;
			var isTransitionRange = bytes[0] == 0x20
				&& bytes[1] == 0x02;
			var isDocumentationPrefix = bytes[0] == 0x3F
				&& (bytes[1] & 0xF0) == 0xF0;
			return isGlobalUnicast == false
				|| isDocumentationRange == true
				|| isSpecialPurposeRange == true
				|| isTransitionRange == true
				|| isDocumentationPrefix == true;
		}

		if (address.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(address) == true)
		{
			return true;
		}

		var ipv4 = address.GetAddressBytes();
		return ipv4[0] == 0
			|| ipv4[0] == 10
			|| ipv4[0] == 100 && ipv4[1] >= 64 && ipv4[1] <= 127
			|| ipv4[0] == 127
			|| ipv4[0] == 169 && ipv4[1] == 254
			|| ipv4[0] == 172 && ipv4[1] >= 16 && ipv4[1] <= 31
			|| ipv4[0] == 192 && ipv4[1] == 0 && ipv4[2] == 0
			|| ipv4[0] == 192 && ipv4[1] == 0 && ipv4[2] == 2
			|| ipv4[0] == 192 && ipv4[1] == 88 && ipv4[2] == 99
			|| ipv4[0] == 192 && ipv4[1] == 168
			|| ipv4[0] == 198 && (ipv4[1] == 18 || ipv4[1] == 19)
			|| ipv4[0] == 198 && ipv4[1] == 51 && ipv4[2] == 100
			|| ipv4[0] == 203 && ipv4[1] == 0 && ipv4[2] == 113
			|| ipv4[0] >= 224;
	}
}
