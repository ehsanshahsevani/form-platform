using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.Integrations;

namespace FormPlatform.Integration.Application.Integrations;

public interface IIntegrationManagementService
{
	Task<Result<IReadOnlyList<IntegrationResponse>>> ListAsync(
		Guid tenantId,
		CancellationToken cancellationToken);

	Task<Result<IntegrationResponse>> GetAsync(
		Guid tenantId,
		Guid integrationId,
		CancellationToken cancellationToken);

	Task<Result<IntegrationResponse>> RenameAsync(
		Guid tenantId,
		Guid integrationId,
		string name,
		CancellationToken cancellationToken);

	Task<Result<IntegrationResponse>> SetStatusAsync(
		Guid tenantId,
		Guid integrationId,
		string status,
		CancellationToken cancellationToken);

	Task<Result<IntegrationResponse>> ReplacePermissionsAsync(
		Guid tenantId,
		Guid integrationId,
		IReadOnlyList<string> permissions,
		CancellationToken cancellationToken);

	Task<Result<IReadOnlyList<TrustedIssuerConfigurationDto>>> ReadTrustedIssuersAsync(
		Guid tenantId,
		Guid integrationId,
		CancellationToken cancellationToken);

	Task<Result<TrustedIssuerConfigurationDto>> RegisterTrustedIssuerAsync(
		Guid tenantId,
		Guid integrationId,
		RegisterTrustedIssuerRequest request,
		CancellationToken cancellationToken);

	Task<Result<TrustedIssuerConfigurationDto>> UpdateTrustedIssuerAsync(
		Guid tenantId,
		Guid integrationId,
		Guid trustedProviderId,
		RegisterTrustedIssuerRequest request,
		CancellationToken cancellationToken);

	Task<Result<TrustedIssuerConfigurationDto>> SetTrustedIssuerStatusAsync(
		Guid tenantId,
		Guid integrationId,
		Guid trustedProviderId,
		bool isActive,
		CancellationToken cancellationToken);

	Task<Result<TrustedIssuerConfigurationDto>> ReplaceTrustedSigningKeysAsync(
		Guid tenantId,
		Guid integrationId,
		Guid trustedProviderId,
		IReadOnlyList<TrustedSigningKeyDto> trustedSigningKeys,
		CancellationToken cancellationToken);

	Task<Result> SetTokenExchangeStatusAsync(
		Guid tenantId,
		Guid integrationId,
		bool isEnabled,
		CancellationToken cancellationToken);

	Task<Result> SetDirectTrustStatusAsync(
		Guid tenantId,
		Guid integrationId,
		bool isEnabled,
		CancellationToken cancellationToken);
}
