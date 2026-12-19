using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Integration.Domain.Integrations;
using FormPlatform.TenantManagement.Contracts.Memberships;
using IntegrationAggregate = FormPlatform.Integration.Domain.Integrations.Integration;
using Microsoft.Extensions.Logging;

namespace FormPlatform.Integration.Application.Integrations;

public sealed class IntegrationRegistrationService(
	IIntegrationRepository integrations,
	ITenantDirectoryReader tenants,
	IRuntimeAudienceCatalog audienceCatalog,
	IClock clock,
	ILogger<IntegrationRegistrationService> logger) : IIntegrationRegistrationService
{
	public async Task<Result<IntegrationResponse>> RegisterAsync(
		Guid authorizedTenantId,
		CreateIntegrationRequest request,
		CancellationToken cancellationToken)
	{
		if (authorizedTenantId == Guid.Empty)
		{
			return Failure(
				IntegrationErrorCodes.InvalidRegistration,
				"A Tenant ID is required.");
		}

		var tenantStatus = await tenants.ReadAvailabilityAsync(
			authorizedTenantId,
			cancellationToken);
		if (tenantStatus != TenantAvailabilityStatus.Active)
		{
			return Failure(
				IntegrationErrorCodes.TenantUnavailable,
				"The selected Tenant is not available.");
		}

		var requestedAudiences = ResolveAudiences(request.Audiences, audienceCatalog.RuntimeAudiences);
		if (requestedAudiences is null)
		{
			return Failure(
				IntegrationErrorCodes.InvalidRegistration,
				"One or more requested audiences are not configured for this API.");
		}

		if (string.IsNullOrWhiteSpace(request.ClientIdentifier) == false)
		{
			var existingIntegration = await integrations.FindByClientIdentifierAsync(
				request.ClientIdentifier.Trim().ToUpperInvariant(),
				cancellationToken);
			if (existingIntegration is not null)
			{
				return Failure(
					IntegrationErrorCodes.ClientIdentifierConflict,
					"The client identifier is already registered.");
			}
		}

		IntegrationAggregate integration;
		try
		{
			integration = IntegrationAggregate.Create(
				authorizedTenantId,
				request.Name,
				request.ClientIdentifier,
				clock.UtcNow);

			integration.AllowClientAuthenticationMethod(
				IntegrationClientAuthenticationMethods.ClientSecretBasic,
				clock.UtcNow);
			var requestedPermissions = ResolvePermissions(request.Permissions);
			if (requestedPermissions is null)
			{
				return Failure(
					IntegrationErrorCodes.InvalidRegistration,
					"One or more requested permissions are not supported.");
			}

			foreach (var permission in requestedPermissions)
			{
				integration.GrantPermission(permission, clock.UtcNow);
			}

			foreach (var audience in requestedAudiences)
			{
				integration.RegisterAudience(audience, clock.UtcNow);
			}
		}
		catch (ArgumentException)
		{
			return Failure(
				IntegrationErrorCodes.InvalidRegistration,
				"The Integration registration details are invalid.");
		}

		await integrations.AddAsync(integration, cancellationToken);
		await integrations.SaveChangesAsync(cancellationToken);
		logger.LogInformation(
			"Integration registered {IntegrationId} for {TenantId}",
			integration.Id,
			authorizedTenantId);

		return Result<IntegrationResponse>.Success(Map(integration));
	}

	private static Result<IntegrationResponse> Failure(string code, string description)
	{
		return Result<IntegrationResponse>.Failure(new Error(code, description));
	}

	private static IReadOnlyList<IntegrationPermission>? ResolvePermissions(IReadOnlyList<string>? permissionCodes)
	{
		if (permissionCodes is null)
		{
			return Array.Empty<IntegrationPermission>();
		}

		var permissions = new List<IntegrationPermission>();
		foreach (var permissionCode in permissionCodes)
		{
			var permission = permissionCode switch
			{
				IntegrationPermissionCodes.FormMetadataRead => IntegrationPermission.FormMetadataRead,
				IntegrationPermissionCodes.FormRuntimeAccess => IntegrationPermission.FormRuntimeAccess,
				IntegrationPermissionCodes.SubmissionCreate => IntegrationPermission.SubmissionCreate,
				IntegrationPermissionCodes.SubmissionRead => IntegrationPermission.SubmissionRead,
				IntegrationPermissionCodes.TenantFormManagement => IntegrationPermission.TenantFormManagement,
				IntegrationPermissionCodes.PlatformFormManagement => IntegrationPermission.PlatformFormManagement,
				IntegrationPermissionCodes.PlatformAdminProvisioning => IntegrationPermission.PlatformAdminProvisioning,
				IntegrationPermissionCodes.TenantAdminProvisioning => IntegrationPermission.TenantAdminProvisioning,
				_ => (IntegrationPermission?)null
			};
			if (permission.HasValue == false)
			{
				return null;
			}

			permissions.Add(permission.Value);
		}

		return permissions.Distinct().ToArray();
	}

	private static IReadOnlyList<string>? ResolveAudiences(
		IReadOnlyList<string>? requestedAudiences,
		IReadOnlySet<string> runtimeAudiences)
	{
		if (requestedAudiences is null)
		{
			return Array.Empty<string>();
		}

		var audiences = requestedAudiences
			.Where(audience => string.IsNullOrWhiteSpace(audience) == false)
			.Select(audience => audience.Trim())
			.Distinct(StringComparer.Ordinal)
			.ToArray();
		if (audiences.Length != requestedAudiences.Count)
		{
			return null;
		}

		if (audiences.Any(audience => runtimeAudiences.Contains(audience) == false) == true)
		{
			return null;
		}

		return audiences;
	}

	private static IntegrationResponse Map(IntegrationAggregate integration)
	{
		var permissions = integration.Permissions
			.Select(ToPermissionCode)
			.OrderBy(permission => permission, StringComparer.Ordinal)
			.ToArray();
		var audiences = integration.AllowedAudiences
			.OrderBy(audience => audience, StringComparer.Ordinal)
			.ToArray();

		return new IntegrationResponse(
			integration.Id,
			integration.TenantId,
			integration.Name,
			integration.ClientIdentifier,
			integration.Status.ToString(),
			permissions,
			audiences,
			integration.CreatedAtUtc,
			integration.UpdatedAtUtc);
	}

	private static string ToPermissionCode(IntegrationPermission permission)
	{
		return permission switch
		{
			IntegrationPermission.FormMetadataRead => IntegrationPermissionCodes.FormMetadataRead,
			IntegrationPermission.FormRuntimeAccess => IntegrationPermissionCodes.FormRuntimeAccess,
			IntegrationPermission.SubmissionCreate => IntegrationPermissionCodes.SubmissionCreate,
			IntegrationPermission.SubmissionRead => IntegrationPermissionCodes.SubmissionRead,
			IntegrationPermission.TenantFormManagement => IntegrationPermissionCodes.TenantFormManagement,
			IntegrationPermission.PlatformFormManagement => IntegrationPermissionCodes.PlatformFormManagement,
			IntegrationPermission.PlatformAdminProvisioning => IntegrationPermissionCodes.PlatformAdminProvisioning,
			IntegrationPermission.TenantAdminProvisioning => IntegrationPermissionCodes.TenantAdminProvisioning,
			_ => throw new ArgumentOutOfRangeException(nameof(permission))
		};
	}
}
