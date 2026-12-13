using System.Security.Claims;
using FormPlatform.Application.Abstractions.Tenancy;
using FormPlatform.TenantManagement.Contracts.Memberships;
using Microsoft.AspNetCore.Http;

namespace FormPlatform.Infrastructure.Tenancy;

public sealed class AuthenticatedTenantResolver(
	IHttpContextAccessor accessor,
	ITenantMembershipReader membershipReader) : ITenantResolver
{
	public async Task<TenantResolutionResult> ResolveAsync(CancellationToken cancellationToken)
	{
		var principal = accessor.HttpContext?.User;
		if (principal?.Identity?.IsAuthenticated != true)
		{
			return TenantResolutionResult.Failure(TenantResolutionFailureReason.NotAuthenticated);
		}

		var tenantClaims = principal.FindAll("tenant_id")
			.Select(claim => claim.Value)
			.Distinct(StringComparer.Ordinal)
			.ToArray();
		if (tenantClaims.Length == 0)
		{
			return TenantResolutionResult.Failure(TenantResolutionFailureReason.NoTenantClaim);
		}

		if (tenantClaims.Length > 1)
		{
			return TenantResolutionResult.Failure(TenantResolutionFailureReason.AmbiguousTenant);
		}

		if (Guid.TryParse(tenantClaims[0], out var tenantId) == false || tenantId == Guid.Empty)
		{
			return TenantResolutionResult.Failure(TenantResolutionFailureReason.TenantNotFound);
		}

		var userIdClaim = principal.FindFirst("sub")?.Value;
		Guid? platformUserId = null;
		if (Guid.TryParse(userIdClaim, out var parsedUserId) && parsedUserId != Guid.Empty)
		{
			platformUserId = parsedUserId;
		}

		if (platformUserId is null)
		{
			return TenantResolutionResult.Failure(TenantResolutionFailureReason.UserNotMember);
		}

		var membership = await membershipReader.CheckMembershipAsync(
			tenantId,
			platformUserId.Value,
			cancellationToken);
		if (membership.Status != TenantMembershipAccessStatus.Active)
		{
			var failureReason = membership.Status switch
			{
				TenantMembershipAccessStatus.Inactive => TenantResolutionFailureReason.TenantInactive,
				_ => TenantResolutionFailureReason.UserNotMember
			};

			return TenantResolutionResult.Failure(
				failureReason);
		}

		return TenantResolutionResult.Success(
			tenantId,
			platformUserId,
			TenantResolutionSource.AuthenticatedClaim);
	}
}
