using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FormPlatform.Identity.Contracts.Authentication;
using FormPlatform.Integration.Contracts.TokenExchange;

namespace FormPlatform.Integration.Infrastructure.Services;

internal sealed class FormPlatformAccessTokenIssuer(IJwtAccessTokenSigner tokenSigner) : IFormPlatformAccessTokenIssuer
{
	public async Task<AccessTokenIssueResult> IssueAsync(
		AccessTokenIssueRequest request,
		CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (request.Authorization.Context is null
			|| string.IsNullOrWhiteSpace(request.ClientIdentifier) == true
			|| string.IsNullOrWhiteSpace(request.Authorization.Audience) == true
			|| request.ExpiresAtUtc <= request.IssuedAtUtc)
		{
			throw new ArgumentException("A valid token-exchange authorization is required.", nameof(request));
		}

		var context = request.Authorization.Context;
		var audience = request.Authorization.Audience ?? string.Empty;
		var claims = new List<Claim>
		{
			new(JwtRegisteredClaimNames.Sub, context.ExternalSubjectId ?? string.Empty),
			new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
			new("client_id", request.ClientIdentifier),
			new("tenant_id", context.TenantId?.ToString() ?? string.Empty),
			new("integration_id", context.IntegrationId?.ToString() ?? string.Empty),
			new("scope", string.Join(' ', request.Authorization.AuthorizedScopes)),
			new("external_issuer", context.Issuer ?? string.Empty),
			new("auth_method", context.AuthenticationMethod?.ToString() ?? string.Empty),
			new("token_purpose", "external_respondent")
		};

		var accessToken = await tokenSigner.IssueRuntimeTokenAsync(
			new JwtAccessTokenRequest(
				audience,
				claims,
				request.IssuedAtUtc,
				request.ExpiresAtUtc),
			cancellationToken);

		var result = new AccessTokenIssueResult(
			accessToken,
			"Bearer",
			request.ExpiresAtUtc);

		return result;
	}
}
