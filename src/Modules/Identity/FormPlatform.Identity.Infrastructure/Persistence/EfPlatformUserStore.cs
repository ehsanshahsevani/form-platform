using FormPlatform.Identity.Application.Users;
using FormPlatform.Identity.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace FormPlatform.Identity.Infrastructure.Persistence;

internal sealed class EfPlatformUserStore(IdentityDbContext db) : IPlatformUserStore
{
	public async Task<PlatformUser?> FindByPhoneNumberAsync(
		string phoneNumber,
		CancellationToken cancellationToken)
	{
		var normalizedPhoneNumber = PlatformPhoneNumber.Create(phoneNumber);
		return await db.PlatformUsers
			.Where(user => user.PhoneNumber == normalizedPhoneNumber)
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<PlatformUser?> FindByIdAsync(
		Guid platformUserId,
		CancellationToken cancellationToken)
	{
		return await db.PlatformUsers
			.Where(user => user.Id == platformUserId)
			.SingleOrDefaultAsync(cancellationToken);
	}

	public async Task<IReadOnlyCollection<PlatformUser>> ReadAllAsync(
		CancellationToken cancellationToken)
	{
		return await db.PlatformUsers
			.OrderBy(user => user.CreatedAtUtc)
			.ToListAsync(cancellationToken);
	}

	public async Task AddAsync(
		PlatformUser platformUser,
		CancellationToken cancellationToken)
	{
		await db.PlatformUsers.AddAsync(platformUser, cancellationToken);
	}

	public async Task SaveChangesAsync(CancellationToken cancellationToken)
	{
		await db.SaveChangesAsync(cancellationToken);
	}
}
