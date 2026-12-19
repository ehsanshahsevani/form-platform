using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Application.Integrations;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.TokenExchange;
using FormPlatform.Integration.Domain.Integrations;
using IntegrationAggregate = FormPlatform.Integration.Domain.Integrations.Integration;

namespace FormPlatform.Integration.Application.ExternalIdentities;

public sealed class ExternalIdentityResolver(
	IIntegrationRepository integrations,
	IDirectTrustTokenValidator directTrustTokenValidator,
	IntegrationExternalIdentityPolicy policy,
	IClock clock) : IDirectTrustAuthenticator
{
	public async Task<ExternalIdentityResolutionResult> ResolveAsync(
		AuthenticatedIntegrationClient authenticatedClient,
		string accessToken,
		string requiredAudience,
		string requiredPermission,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(authenticatedClient);
		var integration = await integrations.FindByIdAsync(
			authenticatedClient.IntegrationId,
			cancellationToken);
		if (integration is null)
		{
			return Reject(ExternalAssertionValidationStatus.IntegrationNotFound);
		}

		if (integration.Status != IntegrationStatus.Active)
		{
			return Reject(ExternalAssertionValidationStatus.IntegrationInactive);
		}

		if (integration.DirectTrustEnabled == false)
		{
			return Reject(ExternalAssertionValidationStatus.DirectTrustDisabled);
		}

		if (string.IsNullOrWhiteSpace(requiredAudience) == true
			|| integration.AllowedAudiences.Contains(requiredAudience) == false)
		{
			return Reject(ExternalAssertionValidationStatus.InvalidAudience);
		}

		if (authenticatedClient.TenantId != integration.TenantId)
		{
			return Reject(ExternalAssertionValidationStatus.IntegrationMismatch);
		}

		if (authenticatedClient.Permissions is null
			|| authenticatedClient.Permissions.Contains(requiredPermission, StringComparer.Ordinal) == false)
		{
			return Reject(ExternalAssertionValidationStatus.PermissionDenied);
		}

		var trustedIssuers = MapTrustedIssuers(integration);
		var evidence = await directTrustTokenValidator.ValidateAsync(
			new ExternalAccessTokenValidationRequest(
				authenticatedClient.IntegrationId,
				accessToken,
				requiredAudience),
			trustedIssuers,
			cancellationToken);
		if (evidence is null)
		{
			return Reject(ExternalAssertionValidationStatus.InvalidAssertion);
		}

		return policy.Evaluate(
			integration,
			evidence,
			authenticatedClient,
			requiredAudience,
			requiredPermission,
			clock.UtcNow);
	}

	private static IReadOnlyList<TrustedIssuerConfigurationDto> MapTrustedIssuers(
		IntegrationAggregate integration)
	{
		return integration.TrustedIssuers
			.Select(issuer => new TrustedIssuerConfigurationDto(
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
				issuer.ExpectedAudiences))
			.ToArray();
	}

	private static ExternalIdentityResolutionResult Reject(ExternalAssertionValidationStatus status)
	{
		return new ExternalIdentityResolutionResult(status, null);
	}
}
