using FormPlatform.Integration.Contracts.Integrations;
using System.Text.Json.Serialization;

namespace FormPlatform.Integration.Contracts.TokenExchange;

public sealed record IntegrationClientAuthenticationRequest(
	[property: JsonPropertyName("client_id")] string ClientIdentifier,
	[property: JsonIgnore] IntegrationClientAuthenticationMethod Method,
	[property: JsonPropertyName("client_secret")] string? ClientSecret,
	[property: JsonPropertyName("client_assertion_type")] string? ClientAssertionType,
	[property: JsonPropertyName("client_assertion")] string? ClientAssertion);

public static class IntegrationClientAuthenticationValues
{
	public const string JwtBearerAssertionType = "urn:ietf:params:oauth:client-assertion-type:jwt-bearer";
	public const string JwtClientAssertionType = "client-authentication+jwt";
}

public sealed record AuthenticatedIntegrationClient(
	[property: JsonPropertyName("integrationId")] Guid IntegrationId,
	[property: JsonPropertyName("tenantId")] Guid TenantId,
	[property: JsonPropertyName("permissions")] IReadOnlySet<string> Permissions) : IIntegrationMachineContext;

[JsonConverter(typeof(JsonStringEnumConverter<IntegrationClientAuthenticationMethod>))]
public enum IntegrationClientAuthenticationMethod
{
	ClientSecretBasic = 1,
	ClientSecretPost = 2,
	PrivateKeyJwt = 3
}

[JsonConverter(typeof(JsonStringEnumConverter<IntegrationClientAuthenticationStatus>))]
public enum IntegrationClientAuthenticationStatus
{
	Authenticated = 1,
	InvalidCredentials = 2,
	IntegrationDisabled = 3,
	IntegrationRevoked = 4,
	CredentialExpired = 5,
	CredentialRevoked = 6,
	Unavailable = 7
}

public sealed record IntegrationClientAuthenticationResult(
	IntegrationClientAuthenticationStatus Status,
	AuthenticatedIntegrationClient? Client);

[JsonConverter(typeof(JsonStringEnumConverter<IntegrationCredentialStatus>))]
public enum IntegrationCredentialStatus
{
	Active = 1,
	Expired = 2,
	Revoked = 3
}

public sealed record IntegrationCredentialDescriptor(
	[property: JsonPropertyName("credentialId")] Guid CredentialId,
	[property: JsonPropertyName("status")] IntegrationCredentialStatus Status,
	[property: JsonPropertyName("createdAtUtc")] DateTime CreatedAtUtc,
	[property: JsonPropertyName("expiresAtUtc")] DateTime? ExpiresAtUtc,
	[property: JsonPropertyName("revokedAtUtc")] DateTime? RevokedAtUtc);

/// <summary>Contains a newly issued secret and must be returned only once to an authorized operator.</summary>
public sealed record IntegrationCredentialIssue(
	[property: JsonPropertyName("credentialId")] Guid CredentialId,
	[property: JsonPropertyName("clientSecret")] string ClientSecret,
	[property: JsonPropertyName("expiresAtUtc")] DateTime? ExpiresAtUtc);

public sealed record IntegrationClientSigningKeyDescriptor(
	[property: JsonPropertyName("keyId")] string KeyId,
	[property: JsonPropertyName("algorithm")] string Algorithm,
	[property: JsonPropertyName("publicKeyMaterial")] string PublicKeyMaterial,
	[property: JsonPropertyName("createdAtUtc")] DateTime CreatedAtUtc,
	[property: JsonPropertyName("revokedAtUtc")] DateTime? RevokedAtUtc);

public sealed record IntegrationClientSigningKeyRegistration(
	[property: JsonPropertyName("keyId")] string KeyId,
	[property: JsonPropertyName("algorithm")] string Algorithm,
	[property: JsonPropertyName("publicKeyMaterial")] string PublicKeyMaterial);

public interface IIntegrationClientAuthenticator
{
	Task<IntegrationClientAuthenticationResult> AuthenticateAsync(
		IntegrationClientAuthenticationRequest request,
		CancellationToken cancellationToken);
}

public interface IIntegrationClientSecretVerifier
{
	Task<bool> VerifyAsync(
		Guid integrationId,
		string clientSecret,
		CancellationToken cancellationToken);
}

public interface IPrivateKeyJwtClientAssertionValidator
{
	Task<bool> ValidateAsync(
		string clientIdentifier,
		string authorizationServerIssuer,
		string clientAssertionType,
		string clientAssertion,
		CancellationToken cancellationToken);
}

public interface IIntegrationClientSigningKeyReader
{
	Task<IReadOnlyList<IntegrationClientSigningKeyDescriptor>> ReadAsync(
		Guid integrationId,
		CancellationToken cancellationToken);
}

public interface IIntegrationClientSigningKeyManager
{
	Task RegisterAsync(
		Guid integrationId,
		IntegrationClientSigningKeyRegistration signingKey,
		CancellationToken cancellationToken);

	Task RevokeAsync(
		Guid integrationId,
		string keyId,
		CancellationToken cancellationToken);
}

public interface IIntegrationCredentialLifecycle
{
	Task<IntegrationCredentialIssue> IssueAsync(
		Guid integrationId,
		DateTime? expiresAtUtc,
		CancellationToken cancellationToken);

	/// <summary>
	/// Issues a replacement credential while the current credential remains active until explicitly revoked.
	/// </summary>
	Task<IntegrationCredentialIssue> RotateAsync(
		Guid integrationId,
		Guid currentCredentialId,
		DateTime? expiresAtUtc,
		CancellationToken cancellationToken);

	Task RevokeAsync(
		Guid integrationId,
		Guid credentialId,
		CancellationToken cancellationToken);

	Task<IReadOnlyList<IntegrationCredentialDescriptor>> ReadAsync(
		Guid integrationId,
		CancellationToken cancellationToken);
}
