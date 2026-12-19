using FormPlatform.Application.Abstractions;
using FormPlatform.Integration.Application.Integrations;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.TokenExchange;
using IntegrationAggregate = FormPlatform.Integration.Domain.Integrations.Integration;
using Microsoft.Extensions.Logging;

namespace FormPlatform.Integration.Application.TokenExchange;

public sealed class TokenExchangeService(
	IIntegrationRepository integrations,
	IExternalSubjectTokenValidator subjectTokens,
	OAuthTokenExchangeRequestValidator requestValidator,
	ITokenExchangeAuthorizationPolicy authorizationPolicy,
	IFormPlatformAccessTokenIssuer accessTokens,
	OAuthTokenExchangeErrorMapper errors,
	IClock clock,
	ILogger<TokenExchangeService> logger) : ITokenExchangeService
{
	public async Task<OAuthTokenExchangeResult> ExchangeAsync(
		AuthenticatedIntegrationClient client,
		OAuthTokenExchangeRequest request,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(client);
		ArgumentNullException.ThrowIfNull(request);

		var requestValidation = requestValidator.Validate(request);
		if (requestValidation.Status != TokenExchangeStatus.Allowed)
		{
			return Failure(requestValidation.Status);
		}

		var integration = await integrations.FindByIdAsync(client.IntegrationId, cancellationToken);
		if (integration is null)
		{
			return Failure(TokenExchangeStatus.IntegrationNotFound);
		}

		if (integration.TenantId != client.TenantId)
		{
			return Failure(TokenExchangeStatus.IntegrationMismatch);
		}

		var audience = request.Audience;
		if (string.IsNullOrWhiteSpace(request.Resource) == false)
		{
			if (string.IsNullOrWhiteSpace(audience) == false
				&& string.Equals(audience, request.Resource, StringComparison.Ordinal) == false)
			{
				return Failure(TokenExchangeStatus.InvalidAudience);
			}

			audience = request.Resource;
		}

		var trustedIssuers = MapTrustedIssuers(integration);

		var evidence = await subjectTokens.ValidateAsync(
			new SubjectTokenValidationRequest(
				client.IntegrationId,
				request.SubjectToken,
				request.SubjectTokenType),
			trustedIssuers,
			cancellationToken);
		
		if (evidence is null)
		{
			return Failure(TokenExchangeStatus.InvalidSubjectToken);
		}

		var authorization = authorizationPolicy.Evaluate(
			integration,
			new TokenExchangeAuthorizationRequest(
				client,
				evidence,
				audience ?? string.Empty,
				requestValidation.RequestedScopes,
				clock.UtcNow));
		if (authorization.Status != TokenExchangeStatus.Allowed || authorization.Context is null)
		{
			return Failure(authorization.Status);
		}

		var nowUtc = clock.UtcNow;
		var expiresAtUtc = nowUtc.AddMinutes(10);

		if (evidence.ExpiresAtUtc < expiresAtUtc)
		{
			expiresAtUtc = evidence.ExpiresAtUtc;
		}

		var issuedToken = await accessTokens.IssueAsync(
			new AccessTokenIssueRequest(
				authorization,
				integration.ClientIdentifier,
				nowUtc,
				expiresAtUtc),
			cancellationToken);

		var response = new OAuthTokenExchangeResponse(
			issuedToken.AccessToken,
			OAuthTokenExchangeValues.AccessTokenType,
			issuedToken.TokenType,
			Math.Max(0, (int)(issuedToken.ExpiresAtUtc - nowUtc).TotalSeconds),
			string.Join(' ', authorization.AuthorizedScopes));

		logger.LogInformation(
			"Integration token exchange succeeded for {IntegrationId} and {TenantId}",
			client.IntegrationId,
			client.TenantId);
		return new OAuthTokenExchangeResult(response, null);
	}

	private OAuthTokenExchangeResult Failure(TokenExchangeStatus status)
	{
		return new OAuthTokenExchangeResult(null, errors.Map(status));
	}

	private static IReadOnlyList<TrustedIssuerConfigurationDto> MapTrustedIssuers(IntegrationAggregate integration)
	{
		return integration.TrustedIssuers
			.Select(issuer => new TrustedIssuerConfigurationDto(
				issuer.Issuer,
				issuer.Audience,
				issuer.AllowedAlgorithms,
				issuer.TrustedSigningKeys.Select(key => new TrustedSigningKeyDto(
					key.KeyId,
					key.Algorithm,
					key.PublicKeyMaterial,
					key.SecretReference)).ToArray(),
				issuer.TrustedProviderId,
				issuer.MetadataAddress,
				issuer.JwksUri,
				issuer.Status.ToString(),
				issuer.ExpectedAudiences))
			.ToArray();
	}
}
