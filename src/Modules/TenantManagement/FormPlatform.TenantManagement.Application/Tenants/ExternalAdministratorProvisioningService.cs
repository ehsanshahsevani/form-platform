using FormPlatform.Application.Abstractions;
using FormPlatform.Identity.Contracts.Users;
using FormPlatform.TenantManagement.Application.Roles;
using FormPlatform.TenantManagement.Contracts.Tenants;
using FormPlatform.TenantManagement.Domain.Memberships;
using FormPlatform.TenantManagement.Domain.Tenants;
using Microsoft.Extensions.Logging;

namespace FormPlatform.TenantManagement.Application.Tenants;

internal sealed class ExternalAdministratorProvisioningService(
	ITenantAdministrationRepository tenants,
	IExternalPlatformIdentityProvisioner externalIdentities,
	IPlatformRoleBootstrapper roles,
	IClock clock,
	ILogger<ExternalAdministratorProvisioningService> logger) : IExternalAdministratorProvisioningService
{
	public async Task<ExternalAdministratorProvisioningResponse> EnsurePlatformAdministratorAsync(
		string issuer,
		string subject,
		string phoneNumber,
		string? email,
		CancellationToken cancellationToken)
	{
		var platformUserId = await externalIdentities.EnsurePlatformUserAsync(
			issuer,
			subject,
			phoneNumber,
			email,
			cancellationToken);

		await roles.EnsureRoleAsync(platformUserId, PlatformRole.PlatformAdmin, cancellationToken);
		logger.LogInformation(
			"Platform administrator provisioning completed for {PlatformUserId}",
			platformUserId);

		return new ExternalAdministratorProvisioningResponse(
			platformUserId,
			null,
			"platform-admin");
	}

	public async Task<ExternalAdministratorProvisioningResponse> EnsureTenantAdministratorAsync(
		string issuer,
		string subject,
		string phoneNumber,
		string? email,
		Guid tenantId,
		CancellationToken cancellationToken)
	{
		if (tenantId == Guid.Empty)
		{
			throw new ArgumentException("Tenant ID must be non-empty.", nameof(tenantId));
		}

		var platformUserId = await externalIdentities.EnsurePlatformUserAsync(
			issuer,
			subject,
			phoneNumber,
			email,
			cancellationToken);

		var tenant = await tenants.FindTenantAsync(tenantId, cancellationToken);
		if (tenant is null)
		{
			var tenantCode = $"labrator-{tenantId:N}";

			if (await tenants.TenantCodeExistsAsync(tenantCode, cancellationToken) == true)
			{
				throw new InvalidOperationException("A different Tenant already uses the external Tenant code.");
			}

			tenant = Tenant.Create(
				tenantId,
				tenantCode,
				$"Laboratory {tenantId:D}",
				clock.UtcNow);

			await tenants.AddTenantAsync(tenant, cancellationToken);
		}

		var membership = await tenants.FindMembershipAsync(
			tenantId,
			platformUserId,
			cancellationToken);

		if (membership is null)
		{
			await tenants.AddMembershipAsync(
				TenantMembership.Create(
					tenantId,
					platformUserId,
					MembershipRole.TenantAdmin,
					clock.UtcNow),
				cancellationToken);
		}
		else
		{
			membership.EnsureTenantAdministrator();
		}

		await tenants.SaveChangesAsync(cancellationToken);
		logger.LogInformation(
			"Tenant administrator provisioning completed for {PlatformUserId} and {TenantId}",
			platformUserId,
			tenantId);

		return new ExternalAdministratorProvisioningResponse(
			platformUserId,
			tenantId,
			"tenant-admin");
	}
}
