using FormPlatform.Integration.Contracts.Integrations;
using FormPlatform.Integration.Contracts.TokenExchange;
using System.Text.Json.Serialization;

namespace FormPlatform.Integration.Contracts.ExternalIdentities;

public sealed record TrustedIssuerConfigurationDto(
	[property: JsonPropertyName("issuer")] string Issuer,
	[property: JsonPropertyName("audience")] string Audience,
	[property: JsonPropertyName("allowedAlgorithms")] IReadOnlyList<string> AllowedAlgorithms,
	[property: JsonPropertyName("trustedSigningKeys")] IReadOnlyList<TrustedSigningKeyDto> TrustedSigningKeys,
	[property: JsonPropertyName("trustedProviderId")] Guid TrustedProviderId = default,
	[property: JsonPropertyName("metadataAddress")] string? MetadataAddress = null,
	[property: JsonPropertyName("jwksUri")] string? JwksUri = null,
	[property: JsonPropertyName("status")] string Status = "Active",
	[property: JsonPropertyName("expectedAudiences")] IReadOnlyList<string>? ExpectedAudiences = null);

public sealed record TrustedSigningKeyDto(
	[property: JsonPropertyName("keyId")] string KeyId,
	[property: JsonPropertyName("algorithm")] string Algorithm,
	[property: JsonPropertyName("publicKeyMaterial")] string PublicKeyMaterial,
	[property: JsonPropertyName("secretReference")] string? SecretReference = null)
{
	[JsonIgnore]
	public string? ResolvedSecretMaterial { get; init; }
}

public sealed record ExternalAccessTokenValidationRequest(
	[property: JsonPropertyName("integrationId")] Guid IntegrationId,
	[property: JsonPropertyName("access_token")] string AccessToken,
	[property: JsonPropertyName("requiredAudience")] string RequiredAudience);

/// <summary>Evidence returned by a trusted cryptographic verifier using registered issuer configuration.</summary>
public sealed record ValidatedExternalTokenEvidence(
	Guid IntegrationId,
	string Issuer,
	IReadOnlyList<string> Audiences,
	string SigningAlgorithm,
	string SigningKeyId,
	bool SignatureValid,
	DateTime ExpiresAtUtc,
	DateTime? NotBeforeUtc,
	DateTime? IssuedAtUtc,
	string TokenPurpose,
	string ExternalSubjectId,
	IReadOnlyList<string> Scopes,
	IntegrationAuthenticationMethod AuthenticationMethod,
	string? TokenType = null,
	string? ClientIdentifier = null,
	string? TokenId = null,
	Guid? ExternalTenantId = null,
	string? PhoneNumber = null,
	string? Email = null);

[JsonConverter(typeof(JsonStringEnumConverter<ExternalAssertionValidationStatus>))]
public enum ExternalAssertionValidationStatus
{
	Valid = 1,
	IntegrationNotFound = 2,
	IntegrationInactive = 3,
	PermissionDenied = 4,
	ClientCredentialsCannotAuthenticateRespondent = 5,
	UntrustedIssuer = 6,
	InvalidAudience = 7,
	Expired = 8,
	NotYetValid = 9,
	InvalidIssuedAt = 10,
	InvalidSignature = 11,
	UnsupportedAlgorithm = 12,
	UntrustedSigningKey = 13,
	InvalidTokenPurpose = 14,
	IntegrationMismatch = 15,
	ExternalSubjectRequired = 16,
	ScopeDenied = 17,
	InvalidAuthenticationMethod = 18,
	InvalidAssertion = 19,
	DirectTrustDisabled = 20,
	InvalidTokenType = 21,
	InvalidTokenClaims = 22
}

[JsonConverter(typeof(JsonStringEnumConverter<IntegrationAuthenticationMethod>))]
public enum IntegrationAuthenticationMethod
{
	ClientCredentials = 1,
	SignedExternalAssertion = 2,
	TokenExchange = 3,
	DirectTrust = 4
}

public sealed record ExternalIdentityResolutionResult(
	ExternalAssertionValidationStatus Status,
	IIntegrationRuntimeContext? Context,
	ValidatedExternalTokenEvidence? Evidence = null);

public interface IDirectTrustTokenValidator
{
	Task<ValidatedExternalTokenEvidence?> ValidateAsync(
		ExternalAccessTokenValidationRequest request,
		IReadOnlyList<TrustedIssuerConfigurationDto> trustedIssuers,
		CancellationToken cancellationToken);
}

public interface IDirectTrustAuthenticator
{
	Task<ExternalIdentityResolutionResult> ResolveAsync(
		AuthenticatedIntegrationClient authenticatedClient,
		string accessToken,
		string requiredAudience,
		string requiredPermission,
		CancellationToken cancellationToken);
}

public interface ITrustedIssuerConfigurationReader
{
	Task<IReadOnlyList<TrustedIssuerConfigurationDto>> ReadAsync(
		Guid integrationId,
		CancellationToken cancellationToken);
}

public interface ITrustedIssuerConfigurationManager
{
	Task RegisterAsync(
		Guid integrationId,
		TrustedIssuerConfigurationDto configuration,
		CancellationToken cancellationToken);

	Task DisableAsync(
		Guid integrationId,
		Guid trustedProviderId,
		CancellationToken cancellationToken);

	Task ActivateAsync(
		Guid integrationId,
		Guid trustedProviderId,
		CancellationToken cancellationToken);

	Task UpdateDiscoveryEndpointsAsync(
		Guid integrationId,
		Guid trustedProviderId,
		string? metadataAddress,
		string? jwksUri,
		CancellationToken cancellationToken);

	Task ReplaceSigningKeysAsync(
		Guid trustedProviderId,
		IReadOnlyList<TrustedSigningKeyDto> trustedSigningKeys,
		CancellationToken cancellationToken);
}
