using System.IdentityModel.Tokens.Jwt;
using FormPlatform.Identity.Contracts.Authentication;

namespace FormPlatform.Identity.Infrastructure.Services;

internal sealed class JwtAccessTokenSigner(RsaJwtKeyRing keyRing) : IJwtAccessTokenSigner
{
	public Task<string> IssueRuntimeTokenAsync(
		JwtAccessTokenRequest request,
		CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		ArgumentNullException.ThrowIfNull(request);

		if (keyRing.RuntimeAudiences.Contains(request.Audience, StringComparer.Ordinal) == false)
		{
			throw new InvalidOperationException("The requested runtime token audience is not configured.");
		}

		if (request.ExpiresAtUtc <= request.IssuedAtUtc)
		{
			throw new ArgumentException("Token expiration must be after issue time.", nameof(request));
		}

		var token = new JwtSecurityToken(
			keyRing.Issuer,
			request.Audience,
			request.Claims,
			request.IssuedAtUtc,
			request.ExpiresAtUtc,
			keyRing.SigningCredentials);

		token.Header["typ"] = "at+jwt";

		var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
		return Task.FromResult(accessToken);
	}
}
