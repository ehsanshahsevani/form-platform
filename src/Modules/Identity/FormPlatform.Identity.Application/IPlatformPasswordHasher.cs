using FormPlatform.Identity.Domain;

namespace FormPlatform.Identity.Application;

public interface IPlatformPasswordHasher
{
	string Hash(PlatformUser user, string password);
	PasswordVerification Verify(PlatformUser user, string passwordHash, string password);
}
