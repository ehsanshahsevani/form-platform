using FormPlatform.Identity.Contracts;
using FormPlatform.TenantManagement.Application;
using Microsoft.EntityFrameworkCore;

namespace FormPlatform.TenantManagement.Infrastructure;

internal sealed class PlatformRoleBootstrapper(TenantManagementDbContext db) : IPlatformRoleBootstrapper
{
	public async Task EnsureRoleAsync(
		Guid platformUserId,
		PlatformRole role,
		CancellationToken cancellationToken)
	{
		if (platformUserId == Guid.Empty || Enum.IsDefined(role) == false)
		{
			throw new ArgumentException("A valid Platform User and role are required.");
		}

		var exists = await db.PlatformRoles
			.Where(item => item.PlatformUserId == platformUserId)
			.Where(item => item.Role == (int)role)
			.AnyAsync(cancellationToken);
		if (exists == true)
		{
			return;
		}

		await db.PlatformRoles.AddAsync(
			new PlatformRoleRecord
			{
				PlatformUserId = platformUserId,
				Role = (int)role
			},
			cancellationToken);
		await db.SaveChangesAsync(cancellationToken);
	}
}
