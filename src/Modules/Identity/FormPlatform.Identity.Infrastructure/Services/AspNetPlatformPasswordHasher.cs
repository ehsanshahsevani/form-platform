using FormPlatform.Identity.Application.Passwords;
using FormPlatform.Identity.Domain.Users;
using Microsoft.AspNetCore.Identity;

namespace FormPlatform.Identity.Infrastructure.Services;

internal sealed class AspNetPlatformPasswordHasher(IPasswordHasher<PlatformUser> passwordHasher) : IPlatformPasswordHasher
{
	public string Hash(PlatformUser user, string password)
	{
		return passwordHasher.HashPassword(user, password);
	}

	public PasswordVerification Verify(PlatformUser user, string passwordHash, string password)
	{
		var result = passwordHasher.VerifyHashedPassword(user, passwordHash, password);
		return result switch
		{
			PasswordVerificationResult.Success => PasswordVerification.Succeeded,
			PasswordVerificationResult.SuccessRehashNeeded => PasswordVerification.RehashRequired,
			_ => PasswordVerification.Failed
		};
	}
}
