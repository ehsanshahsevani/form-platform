using FormPlatform.Application.Abstractions;
using FormPlatform.Identity.Contracts.Authentication;
using FormPlatform.TenantManagement.Contracts.Tenants;

namespace FormPlatform.TenantManagement.Application.Tenants;

public interface ITenantAccessService
{
	Task<Result<IReadOnlyList<TenantSelectionOption>>> ReadAvailableTenantsAsync(
		string selectionTicket,
		CancellationToken cancellationToken);

	Task<Result<ManagementTokenSet>> SelectTenantAsync(
		TenantSelectionRequest request,
		CancellationToken cancellationToken);

	Task<Result<ManagementTokenSet>> SelectPlatformScopeAsync(
		PlatformScopeSelectionRequest request,
		CancellationToken cancellationToken);

	Task<Result<ManagementTokenSet>> AcceptInvitationAsync(
		AcceptTenantInvitationRequest request,
		CancellationToken cancellationToken);
}
