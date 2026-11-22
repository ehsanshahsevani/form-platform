using System.Security.Claims;
using FormPlatform.Application.Abstractions.Tenancy;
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

		var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
		Guid? userId = null;
		if (Guid.TryParse(userIdClaim, out var parsedUserId) && parsedUserId != Guid.Empty)
		{
			userId = parsedUserId;
		}

		if (userId is null)
		{
			return TenantResolutionResult.Failure(TenantResolutionFailureReason.UserNotMember);
		}

		var membership = await membershipReader.ReadMembershipAsync(
			tenantId,
			userId.Value,
			cancellationToken);
		if (membership.IsSuccess == false)
		{
			return TenantResolutionResult.Failure(
				membership.FailureReason ?? TenantResolutionFailureReason.UserNotMember);
		}

		return TenantResolutionResult.Success(
			tenantId,
			userId,
			TenantResolutionSource.AuthenticatedClaim);
	}
}
