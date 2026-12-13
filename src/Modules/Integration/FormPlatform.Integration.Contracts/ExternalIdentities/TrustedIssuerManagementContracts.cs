using System.Text.Json.Serialization;

namespace FormPlatform.Integration.Contracts.ExternalIdentities;

public sealed record RegisterTrustedIssuerRequest(
	[property: JsonPropertyName("issuer")] string Issuer,
	[property: JsonPropertyName("expectedAudiences")] IReadOnlyList<string> ExpectedAudiences,
	[property: JsonPropertyName("allowedAlgorithms")] IReadOnlyList<string> AllowedAlgorithms,
	[property: JsonPropertyName("trustedSigningKeys")] IReadOnlyList<TrustedSigningKeyDto> TrustedSigningKeys,
	[property: JsonPropertyName("metadataAddress")] string? MetadataAddress = null,
	[property: JsonPropertyName("jwksUri")] string? JwksUri = null);

public sealed record TrustedIssuerStatusRequest(
	[property: JsonPropertyName("isActive")] bool IsActive);

public sealed record IntegrationFlowStatusRequest(
	[property: JsonPropertyName("isEnabled")] bool IsEnabled);
