using FormPlatform.Application.Abstractions.Tenancy;

namespace FormPlatform.Infrastructure.Tenancy;

public sealed class UnavailableTenantMembershipReader : ITenantMembershipReader
{
	public Task<TenantMembershipResult> ReadMembershipAsync(
		Guid tenantId,
		Guid userId,
		CancellationToken cancellationToken)
	{
		var result = TenantMembershipResult.Failure(
			TenantResolutionFailureReason.UserNotMember,
			"TenantManagement membership verification is not implemented; access is denied.");
		return Task.FromResult(result);
	}
}
