using FormPlatform.Application.Abstractions.Tenancy;
using Microsoft.AspNetCore.Http;

namespace FormPlatform.Infrastructure.Tenancy;

public sealed class DevelopmentHeaderTenantResolver(IHttpContextAccessor accessor) : ITenantResolver
{
	public Task<TenantResolutionResult> ResolveAsync(CancellationToken cancellationToken)
	{
		var request = accessor.HttpContext?.Request;
		if (request is null)
		{
			return Task.FromResult(TenantResolutionResult.Failure(TenantResolutionFailureReason.ResolutionNotAvailable));
		}

		var tenantHeader = request.Headers["X-Tenant-Id"].FirstOrDefault();
		if (Guid.TryParse(tenantHeader, out var tenantId) == false || tenantId == Guid.Empty)
		{
			return Task.FromResult(TenantResolutionResult.Failure(TenantResolutionFailureReason.ResolutionNotAvailable));
		}

		var userHeader = request.Headers["X-User-Id"].FirstOrDefault();
		Guid? userId = null;
		if (Guid.TryParse(userHeader, out var parsedUserId) && parsedUserId != Guid.Empty)
		{
			userId = parsedUserId;
		}

		return Task.FromResult(TenantResolutionResult.Success(
			tenantId,
			userId,
			TenantResolutionSource.DevelopmentHeader));
	}
}
