namespace FormPlatform.Identity.Contracts.Users;

public interface IExternalPlatformIdentityProvisioner
{
	Task<Guid> EnsurePlatformUserAsync(
		string issuer,
		string subject,
		string phoneNumber,
		string? email,
		CancellationToken cancellationToken);

	Task<Guid?> FindPlatformUserIdAsync(
		string issuer,
		string subject,
		CancellationToken cancellationToken);
}
