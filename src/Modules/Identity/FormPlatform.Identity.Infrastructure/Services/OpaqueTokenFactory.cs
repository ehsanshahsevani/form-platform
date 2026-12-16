using System.Security.Cryptography;
using FormPlatform.Identity.Application.Tokens;

namespace FormPlatform.Identity.Infrastructure.Services;

internal sealed class OpaqueTokenFactory : ISelectionTicketTokenFactory, IRefreshTokenFactory
{
	public (string Token, string Hash) Create()
	{
		var randomBytes = RandomNumberGenerator.GetBytes(32);

		var token = Convert.ToBase64String(randomBytes)
			.TrimEnd('=')
			.Replace('+', '-')
			.Replace('/', '_');

		return (token, Hash(token));
	}

	public string Hash(string token)
	{
		var tokenHash = SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token));
		return Convert.ToHexString(tokenHash);
	}
}
