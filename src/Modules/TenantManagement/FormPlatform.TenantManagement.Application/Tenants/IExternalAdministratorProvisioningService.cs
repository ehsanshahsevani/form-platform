using FormPlatform.TenantManagement.Contracts.Tenants;

namespace FormPlatform.TenantManagement.Application.Tenants;

public interface IExternalAdministratorProvisioningService
{
	Task<ExternalAdministratorProvisioningResponse> EnsurePlatformAdministratorAsync(
		string issuer,
		string subject,
		string phoneNumber,
		string? email,
		CancellationToken cancellationToken);

	Task<ExternalAdministratorProvisioningResponse> EnsureTenantAdministratorAsync(
		string issuer,
		string subject,
		string phoneNumber,
		string? email,
		Guid tenantId,
		CancellationToken cancellationToken);
}
