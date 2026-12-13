namespace FormPlatform.Identity.Application.Otp;

public interface IOtpHashService
{
	(string Hash, byte[] Salt) Create(string phoneNumber, string purpose, string code);
	string Hash(string phoneNumber, string purpose, string code, byte[] salt);
}
