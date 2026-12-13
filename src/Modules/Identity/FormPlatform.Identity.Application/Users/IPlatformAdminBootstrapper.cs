namespace FormPlatform.Identity.Application.Users;

public interface IPlatformAdminBootstrapper
{
	Task<Guid> EnsureInitialPlatformAdminAsync(
		string phoneNumber,
		string email,
		string password,
		CancellationToken cancellationToken);
}
