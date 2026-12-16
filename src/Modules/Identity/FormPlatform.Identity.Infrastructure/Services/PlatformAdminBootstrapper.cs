using FormPlatform.Identity.Application.Users;
using FormPlatform.Identity.Domain.Users;
using FormPlatform.Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FormPlatform.Identity.Infrastructure.Services;

internal sealed class PlatformAdminBootstrapper(
	IdentityDbContext db,
	IPasswordHasher<PlatformUser> passwordHasher) : IPlatformAdminBootstrapper
{
	public async Task<Guid> EnsureInitialPlatformAdminAsync(
		string phoneNumber,
		string email,
		string password,
		CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(password) == true || password.Length < 12)
		{
			throw new InvalidOperationException("The bootstrap password must contain at least 12 characters.");
		}

		var canonicalPhone = PlatformPhoneNumber.Create(phoneNumber);
		var canonicalEmail = PlatformEmailAddress.Create(email);

		var existing = await db.PlatformUsers
			.Where(user => user.PhoneNumber == canonicalPhone)
			.SingleOrDefaultAsync(cancellationToken);

		if (existing is not null)
		{
			return existing.Id;
		}

		var existingUserCount = await db.PlatformUsers.CountAsync(cancellationToken);
		if (existingUserCount > 0)
		{
			throw new InvalidOperationException("Initial administrator bootstrap is available only before other Platform Users exist.");
		}

		var nowUtc = DateTime.UtcNow;

		var user = PlatformUser.Create(canonicalPhone, canonicalEmail, nowUtc);

		user.MarkCredentialConfigured(nowUtc);

		var passwordHash = passwordHasher.HashPassword(user, password);

		await db.PlatformUsers.AddAsync(user, cancellationToken);

		await db.Credentials.AddAsync(
			new PlatformCredentialRecord
			{
				PlatformUserId = user.Id,
				PasswordHash = passwordHash,
				UpdatedAtUtc = nowUtc
			},
			cancellationToken);

		await db.SaveChangesAsync(cancellationToken);
		return user.Id;
	}
}
