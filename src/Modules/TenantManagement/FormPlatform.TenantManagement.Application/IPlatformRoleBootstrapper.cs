using FormPlatform.Identity.Contracts;

namespace FormPlatform.TenantManagement.Application;

public interface IPlatformRoleBootstrapper
{
	Task EnsureRoleAsync(
		Guid platformUserId,
		PlatformRole role,
		CancellationToken cancellationToken);
}
