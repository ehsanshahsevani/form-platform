using System.Security.Cryptography;
using System.Text;
using FormPlatform.Identity.Application.Otp;

namespace FormPlatform.Identity.Infrastructure.Services;

internal sealed class HmacOtpHashService(byte[] key) : IOtpHashService
{
	public (string Hash, byte[] Salt) Create(string phoneNumber, string purpose, string code)
	{
		var salt = RandomNumberGenerator.GetBytes(16);
		return (Hash(phoneNumber, purpose, code, salt), salt);
	}

	public string Hash(string phoneNumber, string purpose, string code, byte[] salt)
	{
		var payload = string.Join('|', phoneNumber, purpose, code, Convert.ToHexString(salt));
		var hash = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(payload));
		return Convert.ToHexString(hash);
	}
}
