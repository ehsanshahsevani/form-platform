using FormPlatform.Identity.Application.Passwords;
using Microsoft.EntityFrameworkCore;

namespace FormPlatform.Identity.Infrastructure.Persistence;

internal sealed class EfPlatformPasswordCredentialStore(IdentityDbContext db) : IPlatformPasswordCredentialStore
{
	public async Task<PasswordCredentialState?> ReadAsync(
		Guid platformUserId,
		CancellationToken cancellationToken)
	{
		var credential = await db.Credentials
			.Where(item => item.PlatformUserId == platformUserId)
			.SingleOrDefaultAsync(cancellationToken);

		if (credential is null)
		{
			return null;
		}

		return new PasswordCredentialState(
			credential.PlatformUserId,
			credential.PasswordHash,
			credential.FailedAccessCount,
			credential.LockoutEndUtc);
	}

	public async Task AddAsync(
		Guid platformUserId,
		string passwordHash,
		DateTime nowUtc,
		CancellationToken cancellationToken)
	{
		var credential = new PlatformCredentialRecord
		{
			PlatformUserId = platformUserId,
			PasswordHash = passwordHash,
			UpdatedAtUtc = nowUtc
		};

		await db.Credentials.AddAsync(credential, cancellationToken);
		await db.SaveChangesAsync(cancellationToken);
	}

	public async Task UpdatePasswordHashAsync(
		Guid platformUserId,
		string passwordHash,
		DateTime nowUtc,
		CancellationToken cancellationToken)
	{
		var credential = await db.Credentials
			.Where(item => item.PlatformUserId == platformUserId)
			.SingleOrDefaultAsync(cancellationToken);

		if (credential is null)
		{
			throw new InvalidOperationException("The platform password credential does not exist.");
		}

		credential.PasswordHash = passwordHash;
		credential.FailedAccessCount = 0;
		credential.LockoutEndUtc = null;
		credential.UpdatedAtUtc = nowUtc;
		await db.SaveChangesAsync(cancellationToken);
	}

	public async Task UpdateFailureStateAsync(
		Guid platformUserId,
		int failedAccessCount,
		DateTime? lockoutEndUtc,
		DateTime nowUtc,
		CancellationToken cancellationToken)
	{
		var credential = await db.Credentials
			.Where(item => item.PlatformUserId == platformUserId)
			.SingleOrDefaultAsync(cancellationToken);

		if (credential is null)
		{
			return;
		}

		credential.FailedAccessCount = failedAccessCount;
		credential.LockoutEndUtc = lockoutEndUtc;
		credential.UpdatedAtUtc = nowUtc;
		await db.SaveChangesAsync(cancellationToken);
	}
}
