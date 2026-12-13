namespace FormPlatform.Identity.Application.Passwords;

public interface IPlatformPasswordCredentialStore
{
	Task<PasswordCredentialState?> ReadAsync(Guid platformUserId, CancellationToken cancellationToken);
	Task AddAsync(Guid platformUserId, string passwordHash, DateTime nowUtc, CancellationToken cancellationToken);
	Task UpdatePasswordHashAsync(Guid platformUserId, string passwordHash, DateTime nowUtc, CancellationToken cancellationToken);
	Task UpdateFailureStateAsync(Guid platformUserId, int failedAccessCount, DateTime? lockoutEndUtc, DateTime nowUtc, CancellationToken cancellationToken);
}
