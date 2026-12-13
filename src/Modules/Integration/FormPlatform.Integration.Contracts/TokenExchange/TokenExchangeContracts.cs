using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.Integrations;
using System.Text.Json.Serialization;

namespace FormPlatform.Integration.Contracts.TokenExchange;

public static class OAuthTokenExchangeValues
{
	public const string GrantType = "urn:ietf:params:oauth:grant-type:token-exchange";
	public const string AccessTokenType = "urn:ietf:params:oauth:token-type:access_token";
	public const string JwtBearerTokenType = "urn:ietf:params:oauth:token-type:jwt";
}

public static class OAuthTokenExchangeErrorCodes
{
	public const string InvalidRequest = "invalid_request";
	public const string UnauthorizedClient = "unauthorized_client";
	public const string UnsupportedGrantType = "unsupported_grant_type";
	public const string InvalidScope = "invalid_scope";
	public const string InvalidTarget = "invalid_target";
}

public sealed record OAuthTokenExchangeRequest(
	[property: JsonPropertyName("grant_type")] string GrantType,
	[property: JsonPropertyName("subject_token")] string SubjectToken,
	[property: JsonPropertyName("subject_token_type")] string SubjectTokenType,
	[property: JsonPropertyName("requested_token_type")] string? RequestedTokenType,
	[property: JsonPropertyName("audience")] string? Audience,
	[property: JsonPropertyName("resource")] string? Resource,
	[property: JsonPropertyName("scope")] string? Scope);

public sealed record OAuthTokenExchangeResponse(
	[property: JsonPropertyName("access_token")] string AccessToken,
	[property: JsonPropertyName("issued_token_type")] string IssuedTokenType,
	[property: JsonPropertyName("token_type")] string TokenType,
	[property: JsonPropertyName("expires_in")] int ExpiresIn,
	[property: JsonPropertyName("scope")] string Scope);

public sealed record OAuthTokenExchangeError(
	[property: JsonPropertyName("error")] string Error,
	[property: JsonPropertyName("error_description")] string? ErrorDescription);

public sealed record OAuthTokenExchangeResult
{
	public OAuthTokenExchangeResult(
		OAuthTokenExchangeResponse? response,
		OAuthTokenExchangeError? error)
	{
		if ((response is null) == (error is null))
		{
			throw new ArgumentException("A token-exchange result must contain either a response or an error.");
		}

		Response = response;
		Error = error;
	}

	public OAuthTokenExchangeResponse? Response { get; }
	public OAuthTokenExchangeError? Error { get; }
}

public sealed record SubjectTokenValidationRequest(
	Guid IntegrationId,
	string SubjectToken,
	string SubjectTokenType);

public sealed record TokenExchangeAuthorizationRequest(
	AuthenticatedIntegrationClient Client,
	ValidatedExternalTokenEvidence SubjectEvidence,
	string Audience,
	IReadOnlyList<string> RequestedScopes,
	DateTime NowUtc);

[JsonConverter(typeof(JsonStringEnumConverter<TokenExchangeStatus>))]
public enum TokenExchangeStatus
{
	Allowed = 1,
	InvalidGrantType = 2,
	UnsupportedSubjectTokenType = 3,
	IntegrationNotFound = 4,
	IntegrationInactive = 5,
	IntegrationAuthenticationRequired = 6,
	IntegrationMismatch = 7,
	TrustedIssuerRequired = 8,
	InvalidSubjectToken = 9,
	InvalidAudience = 10,
	NoAuthorizedScopes = 11,
	DirectTrustDisabled = 12,
	InvalidRequestedTokenType = 13,
	InvalidRequest = 14,
	TokenExchangeDisabled = 15
}

public sealed record TokenExchangeRequestValidationResult(
	TokenExchangeStatus Status,
	IReadOnlyList<string> RequestedScopes);

public sealed record TokenExchangeAuthorizationResult(
	TokenExchangeStatus Status,
	IIntegrationRuntimeContext? Context,
	string? Audience,
	IReadOnlyList<string> AuthorizedScopes);

public sealed record FormPlatformAccessTokenClaims(
	[property: JsonPropertyName("iss")] string Issuer,
	[property: JsonPropertyName("aud")] string Audience,
	[property: JsonPropertyName("sub")] string Subject,
	[property: JsonPropertyName("exp")] long ExpiresAtUnixSeconds,
	[property: JsonPropertyName("iat")] long IssuedAtUnixSeconds,
	[property: JsonPropertyName("jti")] string TokenId,
	[property: JsonPropertyName("client_id")] string ClientIdentifier,
	[property: JsonPropertyName("scope")] string Scope,
	[property: JsonPropertyName("tenant_id")] Guid TenantId,
	[property: JsonPropertyName("integration_id")] Guid IntegrationId);

public sealed record AccessTokenIssueRequest(
	TokenExchangeAuthorizationResult Authorization,
	string ClientIdentifier,
	DateTime IssuedAtUtc,
	DateTime ExpiresAtUtc);

public sealed record AccessTokenIssueResult(
	string AccessToken,
	string TokenType,
	DateTime ExpiresAtUtc);

public sealed record FormPlatformSigningKeyDescriptor(
	string KeyId,
	string Algorithm);

public interface IExternalSubjectTokenValidator
{
	Task<ValidatedExternalTokenEvidence?> ValidateAsync(
		SubjectTokenValidationRequest request,
		IReadOnlyList<TrustedIssuerConfigurationDto> trustedProviders,
		CancellationToken cancellationToken);
}

public interface ITokenExchangeService
{
	Task<OAuthTokenExchangeResult> ExchangeAsync(
		AuthenticatedIntegrationClient client,
		OAuthTokenExchangeRequest request,
		CancellationToken cancellationToken);
}

public interface IFormPlatformAccessTokenIssuer
{
	Task<AccessTokenIssueResult> IssueAsync(
		AccessTokenIssueRequest request,
		CancellationToken cancellationToken);
}

public interface IFormPlatformSigningKeyResolver
{
	Task<FormPlatformSigningKeyDescriptor> ResolveActiveKeyAsync(
		CancellationToken cancellationToken);
}

public interface IFormPlatformTokenSigner
{
	Task<byte[]> SignAsync(
		string keyId,
	ReadOnlyMemory<byte> signingInput,
		CancellationToken cancellationToken);
}
