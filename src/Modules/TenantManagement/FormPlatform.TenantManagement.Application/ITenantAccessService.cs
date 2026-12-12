using FormPlatform.Application.Abstractions;
using FormPlatform.Identity.Contracts;
using FormPlatform.TenantManagement.Contracts;

namespace FormPlatform.TenantManagement.Application;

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
