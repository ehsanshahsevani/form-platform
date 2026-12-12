namespace FormPlatform.Identity.Application;

public interface IPlatformAdminBootstrapper
{
	Task<Guid> EnsureInitialPlatformAdminAsync(
		string phoneNumber,
		string email,
		string password,
		CancellationToken cancellationToken);
}
