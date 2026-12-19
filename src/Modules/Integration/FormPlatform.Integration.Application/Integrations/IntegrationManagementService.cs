using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Integration.Domain.Integrations;
using FormPlatform.Integration.Domain.Security;
using IntegrationAggregate = FormPlatform.Integration.Domain.Integrations.Integration;
using Microsoft.Extensions.Logging;

namespace FormPlatform.Integration.Application.Integrations;

public sealed class IntegrationManagementService(
	IIntegrationRepository integrations,
	IClock clock,
	ILogger<IntegrationManagementService> logger) : IIntegrationManagementService
{
	public async Task<Result<IReadOnlyList<IntegrationResponse>>> ListAsync(
		Guid tenantId,
		CancellationToken cancellationToken)
	{
		if (tenantId == Guid.Empty)
		{
			return IntegrationNotFound<IReadOnlyList<IntegrationResponse>>();
		}

		var items = await integrations.ListByTenantAsync(tenantId, cancellationToken);
		var responses = items.Select(MapIntegration).ToArray();
		return Result<IReadOnlyList<IntegrationResponse>>.Success(responses);
	}

	public async Task<Result<IntegrationResponse>> GetAsync(
		Guid tenantId,
		Guid integrationId,
		CancellationToken cancellationToken)
	{
		var integration = await FindOwnedIntegrationAsync(tenantId, integrationId, cancellationToken);
		if (integration is null)
		{
			return IntegrationNotFound<IntegrationResponse>();
		}

		return Result<IntegrationResponse>.Success(MapIntegration(integration));
	}

	public async Task<Result<IntegrationResponse>> RenameAsync(
		Guid tenantId,
		Guid integrationId,
		string name,
		CancellationToken cancellationToken)
	{
		var integration = await FindOwnedIntegrationAsync(tenantId, integrationId, cancellationToken);
		if (integration is null)
		{
			return IntegrationNotFound<IntegrationResponse>();
		}

		try
		{
			integration.Rename(name, clock.UtcNow);
		}
		catch (ArgumentException)
		{
			return InvalidIntegrationUpdate();
		}

		await integrations.SaveChangesAsync(cancellationToken);
		logger.LogInformation("Integration renamed {IntegrationId} for {TenantId}", integration.Id, tenantId);
		return Result<IntegrationResponse>.Success(MapIntegration(integration));
	}

	public async Task<Result<IntegrationResponse>> SetStatusAsync(
		Guid tenantId,
		Guid integrationId,
		string status,
		CancellationToken cancellationToken)
	{
		var integration = await FindOwnedIntegrationAsync(tenantId, integrationId, cancellationToken);
		if (integration is null)
		{
			return IntegrationNotFound<IntegrationResponse>();
		}

		if (Enum.TryParse<IntegrationStatus>(status, true, out var parsedStatus) == false
			|| Enum.IsDefined(parsedStatus) == false)
		{
			return InvalidIntegrationUpdate();
		}

		try
		{
			if (parsedStatus == IntegrationStatus.Active)
			{
				integration.Activate(clock.UtcNow);
			}
			else if (parsedStatus == IntegrationStatus.Disabled)
			{
				integration.Disable(clock.UtcNow);
			}
			else
			{
				integration.Revoke(clock.UtcNow);
			}
		}
		catch (InvalidOperationException)
		{
			return InvalidIntegrationUpdate();
		}

		await integrations.SaveChangesAsync(cancellationToken);
		logger.LogInformation(
			"Integration status changed to {IntegrationStatus} for {IntegrationId} and {TenantId}",
			parsedStatus,
			integration.Id,
			tenantId);
		return Result<IntegrationResponse>.Success(MapIntegration(integration));
	}

	public async Task<Result<IntegrationResponse>> ReplacePermissionsAsync(
		Guid tenantId,
		Guid integrationId,
		IReadOnlyList<string> permissions,
		CancellationToken cancellationToken)
	{
		var integration = await FindOwnedIntegrationAsync(tenantId, integrationId, cancellationToken);
		if (integration is null)
		{
			return IntegrationNotFound<IntegrationResponse>();
		}

		if (permissions is null)
		{
			return InvalidIntegrationUpdate();
		}

		var parsedPermissions = new List<IntegrationPermission>();
		foreach (var permissionCode in permissions)
		{
			if (TryReadPermission(permissionCode, out var permission) == false)
			{
				return InvalidIntegrationUpdate();
			}

			if (parsedPermissions.Contains(permission) == false)
			{
				parsedPermissions.Add(permission);
			}
		}

		foreach (var permission in integration.Permissions)
		{
			if (parsedPermissions.Contains(permission) == false)
			{
				integration.RevokePermission(permission, clock.UtcNow);
			}
		}

		foreach (var permission in parsedPermissions)
		{
			integration.GrantPermission(permission, clock.UtcNow);
		}

		await integrations.SaveChangesAsync(cancellationToken);
		logger.LogInformation(
			"Integration permissions replaced for {IntegrationId} and {TenantId}",
			integration.Id,
			tenantId);
		return Result<IntegrationResponse>.Success(MapIntegration(integration));
	}

	public async Task<Result<IReadOnlyList<TrustedIssuerConfigurationDto>>> ReadTrustedIssuersAsync(
		Guid tenantId,
		Guid integrationId,
		CancellationToken cancellationToken)
	{
		var integration = await FindOwnedIntegrationAsync(tenantId, integrationId, cancellationToken);
		if (integration is null)
		{
			return IntegrationNotFound<IReadOnlyList<TrustedIssuerConfigurationDto>>();
		}

		var issuers = integration.TrustedIssuers
			.Select(Map)
			.ToArray();
		return Result<IReadOnlyList<TrustedIssuerConfigurationDto>>.Success(issuers);
	}

	public async Task<Result<TrustedIssuerConfigurationDto>> RegisterTrustedIssuerAsync(
		Guid tenantId,
		Guid integrationId,
		RegisterTrustedIssuerRequest request,
		CancellationToken cancellationToken)
	{
		var integration = await FindOwnedIntegrationAsync(tenantId, integrationId, cancellationToken);
		if (integration is null)
		{
			return IntegrationNotFound<TrustedIssuerConfigurationDto>();
		}

		if (request is null
			|| request.TrustedSigningKeys is null
			|| request.ExpectedAudiences is null
			|| request.AllowedAlgorithms is null
			|| request.TrustedSigningKeys.Any(key => key is null) == true)
		{
			return InvalidIssuerConfiguration();
		}

		TrustedIssuerConfiguration configuration;
		try
		{
			var keys = request.TrustedSigningKeys
				.Select(key => new TrustedSigningKeyConfiguration(
					key.KeyId,
					key.Algorithm,
					key.PublicKeyMaterial,
					key.SecretReference))
				.ToArray();
			configuration = TrustedIssuerConfiguration.CreateWithAudiences(
				request.Issuer,
				request.ExpectedAudiences,
				request.AllowedAlgorithms,
				keys,
				request.MetadataAddress,
				request.JwksUri,
				nowUtc: clock.UtcNow);
			integration.RegisterTrustedIssuer(configuration, clock.UtcNow);
		}
		catch (ArgumentException)
		{
			return InvalidIssuerConfiguration();
		}
		catch (InvalidOperationException)
		{
			return InvalidIssuerConfiguration();
		}

		await integrations.SaveChangesAsync(cancellationToken);
		logger.LogInformation(
			"Trusted issuer registered {TrustedProviderId} for {IntegrationId} and {TenantId}",
			configuration.TrustedProviderId,
			integration.Id,
			tenantId);
		return Result<TrustedIssuerConfigurationDto>.Success(Map(configuration));
	}

	public async Task<Result<TrustedIssuerConfigurationDto>> SetTrustedIssuerStatusAsync(
		Guid tenantId,
		Guid integrationId,
		Guid trustedProviderId,
		bool isActive,
		CancellationToken cancellationToken)
	{
		var integration = await FindOwnedIntegrationAsync(tenantId, integrationId, cancellationToken);
		if (integration is null)
		{
			return IntegrationNotFound<TrustedIssuerConfigurationDto>();
		}

		var issuer = FindIssuer(integration, trustedProviderId);
		if (issuer is null)
		{
			return TrustedIssuerNotFound();
		}

		if (isActive == true)
		{
			issuer.Activate(clock.UtcNow);
		}
		else
		{
			issuer.Disable(clock.UtcNow);
		}

		await integrations.SaveChangesAsync(cancellationToken);
		logger.LogInformation(
			"Trusted issuer status changed to {IsActive} for {TrustedProviderId} and {IntegrationId}",
			isActive,
			trustedProviderId,
			integration.Id);
		return Result<TrustedIssuerConfigurationDto>.Success(Map(issuer));
	}

	public async Task<Result<TrustedIssuerConfigurationDto>> UpdateTrustedIssuerAsync(
		Guid tenantId,
		Guid integrationId,
		Guid trustedProviderId,
		RegisterTrustedIssuerRequest request,
		CancellationToken cancellationToken)
	{
		var integration = await FindOwnedIntegrationAsync(tenantId, integrationId, cancellationToken);
		if (integration is null)
		{
			return IntegrationNotFound<TrustedIssuerConfigurationDto>();
		}

		var issuer = FindIssuer(integration, trustedProviderId);
		if (issuer is null)
		{
			return TrustedIssuerNotFound();
		}

		if (request is null
			|| request.TrustedSigningKeys is null
			|| request.ExpectedAudiences is null
			|| request.AllowedAlgorithms is null
			|| request.TrustedSigningKeys.Any(key => key is null) == true)
		{
			return InvalidIssuerConfiguration();
		}

		var keys = request.TrustedSigningKeys
			.Select(key => new TrustedSigningKeyConfiguration(
				key.KeyId,
				key.Algorithm,
				key.PublicKeyMaterial,
				key.SecretReference))
			.ToArray();
		try
		{
			issuer.UpdateTrustConfiguration(
				request.Issuer,
				request.ExpectedAudiences,
				request.AllowedAlgorithms,
				keys,
				clock.UtcNow,
				request.MetadataAddress,
				request.JwksUri);
		}
		catch (ArgumentException)
		{
			return InvalidIssuerConfiguration();
		}
		catch (InvalidOperationException)
		{
			return InvalidIssuerConfiguration();
		}

		await integrations.SaveChangesAsync(cancellationToken);
		logger.LogInformation(
			"Trusted issuer configuration updated {TrustedProviderId} for {IntegrationId} and {TenantId}",
			trustedProviderId,
			integration.Id,
			tenantId);
		return Result<TrustedIssuerConfigurationDto>.Success(Map(issuer));
	}

	public async Task<Result<TrustedIssuerConfigurationDto>> ReplaceTrustedSigningKeysAsync(
		Guid tenantId,
		Guid integrationId,
		Guid trustedProviderId,
		IReadOnlyList<TrustedSigningKeyDto> trustedSigningKeys,
		CancellationToken cancellationToken)
	{
		var integration = await FindOwnedIntegrationAsync(tenantId, integrationId, cancellationToken);
		if (integration is null)
		{
			return IntegrationNotFound<TrustedIssuerConfigurationDto>();
		}

		var issuer = FindIssuer(integration, trustedProviderId);
		if (issuer is null)
		{
			return TrustedIssuerNotFound();
		}

		if (trustedSigningKeys is null || trustedSigningKeys.Any(key => key is null) == true)
		{
			return InvalidIssuerConfiguration();
		}

		var keys = trustedSigningKeys
			.Select(key => new TrustedSigningKeyConfiguration(
				key.KeyId,
				key.Algorithm,
				key.PublicKeyMaterial,
				key.SecretReference))
			.ToArray();
		try
		{
			issuer.ReplaceTrustedSigningKeys(keys, clock.UtcNow);
		}
		catch (ArgumentException)
		{
			return InvalidIssuerConfiguration();
		}

		await integrations.SaveChangesAsync(cancellationToken);
		logger.LogInformation(
			"Trusted signing keys replaced {TrustedProviderId} for {IntegrationId} and {TenantId}",
			trustedProviderId,
			integration.Id,
			tenantId);
		return Result<TrustedIssuerConfigurationDto>.Success(Map(issuer));
	}

	public Task<Result> SetTokenExchangeStatusAsync(
		Guid tenantId,
		Guid integrationId,
		bool isEnabled,
		CancellationToken cancellationToken)
	{
		return SetFlowStatusAsync(
			tenantId,
			integrationId,
			isEnabled,
			(integration, enabled) =>
			{
				if (enabled == true)
				{
					integration.EnableTokenExchange(clock.UtcNow);
				}
				else
				{
					integration.DisableTokenExchange(clock.UtcNow);
				}
			},
			cancellationToken);
	}

	public Task<Result> SetDirectTrustStatusAsync(
		Guid tenantId,
		Guid integrationId,
		bool isEnabled,
		CancellationToken cancellationToken)
	{
		return SetFlowStatusAsync(
			tenantId,
			integrationId,
			isEnabled,
			(integration, enabled) =>
			{
				if (enabled == true)
				{
					integration.EnableDirectTrust(clock.UtcNow);
				}
				else
				{
					integration.DisableDirectTrust(clock.UtcNow);
				}
			},
			cancellationToken);
	}

	private async Task<Result> SetFlowStatusAsync(
		Guid tenantId,
		Guid integrationId,
		bool isEnabled,
		Action<IntegrationAggregate, bool> changeStatus,
		CancellationToken cancellationToken)
	{
		var integration = await FindOwnedIntegrationAsync(tenantId, integrationId, cancellationToken);
		if (integration is null)
		{
			return IntegrationNotFound();
		}

		try
		{
			changeStatus(integration, isEnabled);
		}
		catch (ArgumentException)
		{
			return InvalidFlowConfiguration();
		}
		catch (InvalidOperationException)
		{
			return InvalidFlowConfiguration();
		}

		await integrations.SaveChangesAsync(cancellationToken);
		logger.LogInformation(
			"Integration flow enabled state changed to {IsEnabled} for {IntegrationId} and {TenantId}",
			isEnabled,
			integration.Id,
			tenantId);
		return Result.Success();
	}

	private Task<IntegrationAggregate?> FindOwnedIntegrationAsync(
		Guid tenantId,
		Guid integrationId,
		CancellationToken cancellationToken)
	{
		if (tenantId == Guid.Empty || integrationId == Guid.Empty)
		{
			return Task.FromResult<IntegrationAggregate?>(null);
		}

		return integrations.FindByIdForTenantAsync(integrationId, tenantId, cancellationToken);
	}

	private static TrustedIssuerConfiguration? FindIssuer(
		IntegrationAggregate integration,
		Guid trustedProviderId)
	{
		if (trustedProviderId == Guid.Empty)
		{
			return null;
		}

		return integration.TrustedIssuers
			.SingleOrDefault(issuer => issuer.TrustedProviderId == trustedProviderId);
	}

	private static TrustedIssuerConfigurationDto Map(TrustedIssuerConfiguration issuer)
	{
		return new TrustedIssuerConfigurationDto(
			issuer.Issuer,
			issuer.Audience,
			issuer.AllowedAlgorithms,
			issuer.TrustedSigningKeys
				.Select(key => new TrustedSigningKeyDto(
					key.KeyId,
					key.Algorithm,
					key.PublicKeyMaterial,
					key.SecretReference))
				.ToArray(),
			issuer.TrustedProviderId,
			issuer.MetadataAddress,
			issuer.JwksUri,
			issuer.Status.ToString(),
			issuer.ExpectedAudiences);
	}

	private static IntegrationResponse MapIntegration(IntegrationAggregate integration)
	{
		var permissions = integration.Permissions
			.Select(ReadPermissionCode)
			.Where(code => string.IsNullOrWhiteSpace(code) == false)
			.OrderBy(code => code, StringComparer.Ordinal)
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

	private static string ReadPermissionCode(IntegrationPermission permission)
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
			_ => string.Empty
		};
	}

	private static bool TryReadPermission(string permissionCode, out IntegrationPermission permission)
	{
		permission = permissionCode switch
		{
			IntegrationPermissionCodes.FormMetadataRead => IntegrationPermission.FormMetadataRead,
			IntegrationPermissionCodes.FormRuntimeAccess => IntegrationPermission.FormRuntimeAccess,
			IntegrationPermissionCodes.SubmissionCreate => IntegrationPermission.SubmissionCreate,
			IntegrationPermissionCodes.SubmissionRead => IntegrationPermission.SubmissionRead,
			IntegrationPermissionCodes.TenantFormManagement => IntegrationPermission.TenantFormManagement,
			IntegrationPermissionCodes.PlatformFormManagement => IntegrationPermission.PlatformFormManagement,
			IntegrationPermissionCodes.PlatformAdminProvisioning => IntegrationPermission.PlatformAdminProvisioning,
			IntegrationPermissionCodes.TenantAdminProvisioning => IntegrationPermission.TenantAdminProvisioning,
			_ => (IntegrationPermission)0
		};

		return Enum.IsDefined(permission);
	}

	private static Result<IntegrationResponse> InvalidIntegrationUpdate()
	{
		return Result<IntegrationResponse>.Failure(
			new Error(IntegrationErrorCodes.InvalidRegistration, "The requested Integration update is invalid."));
	}

	private static Result<TValue> IntegrationNotFound<TValue>()
	{
		return Result<TValue>.Failure(
			new Error(IntegrationErrorCodes.NotFound, "The Integration was not found."));
	}

	private static Result<TrustedIssuerConfigurationDto> TrustedIssuerNotFound()
	{
		return Result<TrustedIssuerConfigurationDto>.Failure(
			new Error(IntegrationErrorCodes.NotFound, "The trusted issuer was not found."));
	}

	private static Result<TrustedIssuerConfigurationDto> InvalidIssuerConfiguration()
	{
		return Result<TrustedIssuerConfigurationDto>.Failure(
			new Error(IntegrationErrorCodes.InvalidRegistration, "The trusted issuer configuration is invalid."));
	}

	private static Result InvalidFlowConfiguration()
	{
		return Result.Failure(
			new Error(IntegrationErrorCodes.InvalidRegistration, "The Integration flow configuration is invalid."));
	}

	private static Result IntegrationNotFound()
	{
		return Result.Failure(
			new Error(IntegrationErrorCodes.NotFound, "The Integration was not found."));
	}
}
