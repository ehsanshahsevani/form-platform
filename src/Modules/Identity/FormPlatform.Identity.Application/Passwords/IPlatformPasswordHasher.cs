using FormPlatform.Identity.Domain.Users;

namespace FormPlatform.Identity.Application.Passwords;

public interface IPlatformPasswordHasher
{
	string Hash(PlatformUser user, string password);
	PasswordVerification Verify(PlatformUser user, string passwordHash, string password);
}
