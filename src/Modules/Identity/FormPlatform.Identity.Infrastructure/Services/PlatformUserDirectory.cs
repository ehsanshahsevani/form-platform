using FormPlatform.Identity.Application.Users;
using FormPlatform.Identity.Contracts.Users;

namespace FormPlatform.Identity.Infrastructure.Services;

internal sealed class PlatformUserDirectory(IPlatformUserStore users) : IPlatformUserDirectory
{
	public async Task<PlatformUserDirectoryEntry?> FindByIdAsync(
		Guid platformUserId,
		CancellationToken cancellationToken)
	{
		var user = await users.FindByIdAsync(platformUserId, cancellationToken);
		
		if (user is null)
		{
			return null;
		}

		return new PlatformUserDirectoryEntry(user.Id, user.PhoneNumber.Value, user.Status.ToString());
	}

	public async Task<PlatformUserDirectoryEntry?> FindByPhoneNumberAsync(
		string phoneNumber,
		CancellationToken cancellationToken)
	{
		var user = await users.FindByPhoneNumberAsync(phoneNumber, cancellationToken);
		if (user is null)
		{
			return null;
		}

		return new PlatformUserDirectoryEntry(
			user.Id,
			user.PhoneNumber.Value,
			user.Status.ToString());
	}
}
