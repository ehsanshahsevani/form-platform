using FormPlatform.Application.Abstractions;
using FormPlatform.TenantManagement.Contracts.Tenants;

namespace FormPlatform.TenantManagement.Application.Tenants;

public interface ITenantAdministrationService
{
	Task<Result<TenantResponse>> CreateTenantAsync(
		Guid platformAdminId,
		CreateTenantRequest request,
		CancellationToken cancellationToken);

	Task<Result<IReadOnlyList<TenantResponse>>> ListTenantsAsync(
		Guid platformAdminId,
		CancellationToken cancellationToken);

	Task<Result<TenantResponse>> GetTenantAsync(
		Guid tenantId,
		CancellationToken cancellationToken);

	Task<Result<TenantResponse>> UpdateTenantAsync(
		Guid tenantId,
		UpdateTenantRequest request,
		CancellationToken cancellationToken);

	Task<Result<TenantResponse>> SetTenantStatusAsync(
		Guid tenantId,
		string status,
		CancellationToken cancellationToken);

	Task<Result<IReadOnlyList<TenantMemberResponse>>> ListMembersAsync(
		Guid tenantId,
		CancellationToken cancellationToken);

	Task<Result<TenantMemberResponse>> GetMemberAsync(
		Guid tenantId,
		Guid membershipId,
		CancellationToken cancellationToken);

	Task<Result<TenantMemberResponse>> InviteMemberAsync(
		Guid tenantId,
		InviteTenantMemberRequest request,
		CancellationToken cancellationToken);

	Task<Result<TenantMemberResponse>> AcceptInvitationAsync(
		Guid tenantId,
		Guid platformUserId,
		CancellationToken cancellationToken);

	Task<Result<TenantMemberResponse>> ChangeMemberRoleAsync(
		Guid tenantId,
		Guid membershipId,
		string role,
		CancellationToken cancellationToken);

	Task<Result<TenantMemberResponse>> ChangeMemberStatusAsync(
		Guid tenantId,
		Guid membershipId,
		string status,
		CancellationToken cancellationToken);
}
