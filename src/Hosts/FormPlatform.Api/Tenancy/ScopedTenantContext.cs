using FormPlatform.Application.Abstractions.Tenancy;

namespace FormPlatform.Api.Tenancy;

internal sealed class ScopedTenantContext : ITenantContext
{
	public Guid TenantId { get; private set; }
	public Guid? UserId { get; private set; }
	public bool IsResolved { get; private set; }
	public TenantResolutionSource Source { get; private set; }

	public void Set(TenantResolutionResult result)
	{
		TenantId = Guid.Empty;
		if (result.IsSuccess && result.TenantId.HasValue)
		{
			TenantId = result.TenantId.Value;
		}

		UserId = result.IsSuccess ? result.UserId : null;
		IsResolved = result.IsSuccess;
		Source = result.IsSuccess ? result.Source : TenantResolutionSource.None;
	}
}
