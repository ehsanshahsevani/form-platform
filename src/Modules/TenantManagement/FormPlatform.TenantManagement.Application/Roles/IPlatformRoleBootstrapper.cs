using FormPlatform.Identity.Contracts.Users;

namespace FormPlatform.TenantManagement.Application.Roles;

public interface IPlatformRoleBootstrapper
{
	Task EnsureRoleAsync(
		Guid platformUserId,
		PlatformRole role,
		CancellationToken cancellationToken);
}
