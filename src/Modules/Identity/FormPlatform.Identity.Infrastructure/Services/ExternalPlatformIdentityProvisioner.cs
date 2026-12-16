using FormPlatform.Application.Abstractions;
using FormPlatform.Identity.Application.Users;
using FormPlatform.Identity.Contracts.Users;
using FormPlatform.Identity.Domain.Users;
using FormPlatform.Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FormPlatform.Identity.Infrastructure.Services;

internal sealed class ExternalPlatformIdentityProvisioner(
	IdentityDbContext db,
	IPlatformUserStore users,
	IClock clock) : IExternalPlatformIdentityProvisioner
{
	public async Task<Guid> EnsurePlatformUserAsync(
		string issuer,
		string subject,
		string phoneNumber,
		string? email,
		CancellationToken cancellationToken)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(issuer);
		ArgumentException.ThrowIfNullOrWhiteSpace(subject);
		ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);

		var existingIdentity = await FindIdentityAsync(issuer, subject, cancellationToken);
		if (existingIdentity is not null)
		{
			return existingIdentity.PlatformUserId;
		}

		var user = await users.FindByPhoneNumberAsync(phoneNumber, cancellationToken);
		if (user is null)
		{
			var platformEmail = string.IsNullOrWhiteSpace(email)
				? PlatformEmailAddress.Create($"external-{Guid.NewGuid():N}@labrator.invalid")
				: PlatformEmailAddress.Create(email);

			user = PlatformUser.Create(
				PlatformPhoneNumber.Create(phoneNumber),
				platformEmail,
				clock.UtcNow);
				
			await users.AddAsync(user, cancellationToken);
		}

		await db.ExternalPlatformIdentities.AddAsync(
			new ExternalPlatformIdentityRecord
			{
				Id = Guid.NewGuid(),
				Issuer = issuer,
				Subject = subject,
				PlatformUserId = user.Id,
				LinkedAtUtc = clock.UtcNow
			},
			cancellationToken);

		try
		{
			await users.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateException)
		{
			db.ChangeTracker.Clear();
			var concurrentIdentity = await FindIdentityAsync(issuer, subject, cancellationToken);
			if (concurrentIdentity is not null)
			{
				return concurrentIdentity.PlatformUserId;
			}

			throw;
		}

		return user.Id;
	}

	public async Task<Guid?> FindPlatformUserIdAsync(
		string issuer,
		string subject,
		CancellationToken cancellationToken)
	{
		var identity = await FindIdentityAsync(issuer, subject, cancellationToken);
		return identity?.PlatformUserId;
	}

	private async Task<ExternalPlatformIdentityRecord?> FindIdentityAsync(
		string issuer,
		string subject,
		CancellationToken cancellationToken)
	{
		return await db.ExternalPlatformIdentities
			.Where(identity => identity.Issuer == issuer)
			.Where(identity => identity.Subject == subject)
			.SingleOrDefaultAsync(cancellationToken);
	}
}
