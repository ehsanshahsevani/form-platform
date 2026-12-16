using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FormPlatform.Application.Abstractions;
using FormPlatform.Identity.Application.Authentication;
using FormPlatform.Identity.Application.Common;
using FormPlatform.Identity.Application.Tokens;
using FormPlatform.Identity.Contracts.Authentication;
using FormPlatform.Identity.Contracts.Users;

namespace FormPlatform.Identity.Infrastructure.Services;

internal sealed class JwtManagementTokenIssuer(
	RsaJwtKeyRing keyRing,
	IAuthenticationSessionStore sessions,
	IRefreshTokenFactory refreshTokens,
	IIdentityConfiguration configuration,
	IClock clock) : IManagementTokenIssuer
{
	public async Task<ManagementTokenSet> IssueTenantScopedAsync(
		AuthenticatedPlatformSession session,
		Guid tenantId,
		string tenantRole,
		CancellationToken cancellationToken)
	{
		if (tenantId == Guid.Empty || string.IsNullOrWhiteSpace(tenantRole) == true)
		{
			throw new ArgumentException("A valid Tenant and membership role are required.");
		}

		return await IssueAsync(
			session,
			tenantId,
			tenantRole,
			false,
			cancellationToken);
	}

	public async Task<ManagementTokenSet> IssuePlatformScopedAsync(
		AuthenticatedPlatformSession session,
		CancellationToken cancellationToken)
	{
		return await IssueAsync(
			session,
			null,
			null,
			true,
			cancellationToken);
	}

	public async Task<ManagementTokenSet> RotateTenantScopedAsync(
		AuthenticatedPlatformSession session,
		Guid tenantId,
		string tenantRole,
		string expectedRefreshTokenHash,
		CancellationToken cancellationToken)
	{
		if (tenantId == Guid.Empty || string.IsNullOrWhiteSpace(tenantRole) == true)
		{
			throw new ArgumentException("A valid Tenant and membership role are required.");
		}

		return await RotateAsync(
			session,
			tenantId,
			tenantRole,
			false,
			expectedRefreshTokenHash,
			cancellationToken);
	}

	public async Task<ManagementTokenSet> RotatePlatformScopedAsync(
		AuthenticatedPlatformSession session,
		string expectedRefreshTokenHash,
		CancellationToken cancellationToken)
	{
		return await RotateAsync(
			session,
			null,
			null,
			true,
			expectedRefreshTokenHash,
			cancellationToken);
	}

	private async Task<ManagementTokenSet> IssueAsync(
		AuthenticatedPlatformSession session,
		Guid? tenantId,
		string? tenantRole,
		bool platformAdmin,
		CancellationToken cancellationToken)
	{
		var nowUtc = clock.UtcNow;
		var accessTokenExpiresAtUtc = nowUtc.Add(keyRing.AccessTokenLifetime);
		var refreshTokenExpiresAtUtc = nowUtc.Add(configuration.RefreshTokenLifetime);

		var refreshToken = refreshTokens.Create();

		var claims = CreateClaims(session, tenantId, tenantRole, platformAdmin, nowUtc);

		var token = new JwtSecurityToken(
			keyRing.Issuer,
			keyRing.Audience,
			claims,
			nowUtc,
			accessTokenExpiresAtUtc,
			keyRing.SigningCredentials);
		var accessToken = new JwtSecurityTokenHandler().WriteToken(token);

		var updated = await sessions.SetScopeAndRefreshTokenAsync(
			session.SessionId,
			tenantId,
			tenantRole,
			platformAdmin,
			refreshToken.Hash,
			nowUtc,
			refreshTokenExpiresAtUtc,
			cancellationToken);

		if (updated == false)
		{
			throw new InvalidOperationException("The authentication session is no longer active.");
		}

		return new ManagementTokenSet(
			accessToken,
			accessTokenExpiresAtUtc,
			refreshToken.Token,
			refreshTokenExpiresAtUtc,
			tenantId);
	}

	private async Task<ManagementTokenSet> RotateAsync(
		AuthenticatedPlatformSession session,
		Guid? tenantId,
		string? tenantRole,
		bool platformAdmin,
		string expectedRefreshTokenHash,
		CancellationToken cancellationToken)
	{
		var tokenSet = CreateTokenSet(session, tenantId, tenantRole, platformAdmin);

		var rotated = await sessions.RotateRefreshTokenAsync(
			session.SessionId,
			expectedRefreshTokenHash,
			refreshTokens.Hash(tokenSet.RefreshToken),
			tokenSet.RefreshTokenExpiresAtUtc,
			clock.UtcNow,
			cancellationToken);

		if (rotated == false)
		{
			await sessions.RevokeAsync(session.SessionId, clock.UtcNow, cancellationToken);
			throw new RefreshTokenReuseException();
		}

		return tokenSet;
	}

	private ManagementTokenSet CreateTokenSet(
		AuthenticatedPlatformSession session,
		Guid? tenantId,
		string? tenantRole,
		bool platformAdmin)
	{
		var nowUtc = clock.UtcNow;
		var accessTokenExpiresAtUtc = nowUtc.Add(keyRing.AccessTokenLifetime);
		var refreshTokenExpiresAtUtc = nowUtc.Add(configuration.RefreshTokenLifetime);

		var refreshToken = refreshTokens.Create();

		var claims = CreateClaims(session, tenantId, tenantRole, platformAdmin, nowUtc);

		var token = new JwtSecurityToken(
			keyRing.Issuer,
			keyRing.Audience,
			claims,
			nowUtc,
			accessTokenExpiresAtUtc,
			keyRing.SigningCredentials);

		var accessToken = new JwtSecurityTokenHandler().WriteToken(token);

		return new ManagementTokenSet(
			accessToken,
			accessTokenExpiresAtUtc,
			refreshToken.Token,
			refreshTokenExpiresAtUtc,
			tenantId);
	}

	private static IReadOnlyList<Claim> CreateClaims(
		AuthenticatedPlatformSession session,
		Guid? tenantId,
		string? tenantRole,
		bool platformAdmin,
		DateTime nowUtc)
	{
		var claims = new List<Claim>
		{
			new("sub", session.PlatformUserId.ToString()),
			new("sid", session.SessionId.ToString()),
			new("jti", Guid.NewGuid().ToString("N")),
			new("iat", new DateTimeOffset(nowUtc).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
			new("token_purpose", "management")
		};

		if (tenantId.HasValue == true)
		{
			claims.Add(new Claim("tenant_id", tenantId.Value.ToString()));
			claims.Add(new Claim("tenant_role", tenantRole ?? string.Empty));
		}

		if (platformAdmin == true)
		{
			claims.Add(new Claim("platform_role", PlatformRole.PlatformAdmin.ToString()));
		}

		return claims;
	}
}
