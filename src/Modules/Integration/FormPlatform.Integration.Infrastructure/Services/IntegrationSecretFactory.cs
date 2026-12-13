using System.Security.Cryptography;
using System.Text;

namespace FormPlatform.Integration.Infrastructure.Services;

internal sealed class IntegrationSecretFactory
{
	public (string Secret, string Hash) Create()
	{
		var randomBytes = RandomNumberGenerator.GetBytes(48);
		var secret = Convert.ToBase64String(randomBytes)
			.TrimEnd('=')
			.Replace('+', '-')
			.Replace('/', '_');
		return (secret, Hash(secret));
	}

	public string Hash(string secret)
	{
		var hash = SHA256.HashData(Encoding.UTF8.GetBytes(secret));
		return Convert.ToHexString(hash);
	}
}
