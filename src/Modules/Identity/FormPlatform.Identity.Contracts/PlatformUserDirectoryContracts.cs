namespace FormPlatform.Identity.Contracts;

public sealed record PlatformUserDirectoryEntry(
	Guid PlatformUserId,
	string PhoneNumber,
	string Status);

public interface IPlatformUserDirectory
{
	Task<PlatformUserDirectoryEntry?> FindByIdAsync(
		Guid platformUserId,
		CancellationToken cancellationToken);

	Task<PlatformUserDirectoryEntry?> FindByPhoneNumberAsync(
		string phoneNumber,
	CancellationToken cancellationToken);
}
