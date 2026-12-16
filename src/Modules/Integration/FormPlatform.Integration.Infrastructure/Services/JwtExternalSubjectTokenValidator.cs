using System.Globalization;
using System.Security.Cryptography;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using FormPlatform.Integration.Contracts.TokenExchange;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FormPlatform.Integration.Infrastructure.Services;

internal sealed class JwtExternalSubjectTokenValidator : IExternalSubjectTokenValidator, IDirectTrustTokenValidator
{
	private readonly TrustedIssuerSigningKeyResolver _signingKeys;

	public JwtExternalSubjectTokenValidator(TrustedIssuerSigningKeyResolver signingKeys)
	{
		_signingKeys = signingKeys;
	}

	public Task<ValidatedExternalTokenEvidence?> ValidateAsync(
		SubjectTokenValidationRequest request,
		IReadOnlyList<TrustedIssuerConfigurationDto> trustedProviders,
		CancellationToken cancellationToken)
	{
		return ValidateCoreAsync(request.IntegrationId, request.SubjectToken, trustedProviders, cancellationToken);
	}

	public Task<ValidatedExternalTokenEvidence?> ValidateAsync(
		ExternalAccessTokenValidationRequest request,
		IReadOnlyList<TrustedIssuerConfigurationDto> trustedIssuers,
		CancellationToken cancellationToken)
	{
		return ValidateCoreAsync(request.IntegrationId, request.AccessToken, trustedIssuers, cancellationToken);
	}

	private async Task<ValidatedExternalTokenEvidence?> ValidateCoreAsync(
		Guid integrationId,
		string token,
		IReadOnlyList<TrustedIssuerConfigurationDto> trustedIssuers,
		CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (integrationId == Guid.Empty || string.IsNullOrWhiteSpace(token) == true)
		{
			return null;
		}

		var handler = new JsonWebTokenHandler();
		JsonWebToken parsedToken;
		try
		{
			parsedToken = handler.ReadJsonWebToken(token);
		}
		catch (ArgumentException)
		{
			return null;
		}

		var signingAlgorithm = parsedToken.Alg;
		var signingKeyId = parsedToken.Kid;
		if (string.IsNullOrWhiteSpace(signingAlgorithm) == true
			|| string.IsNullOrWhiteSpace(signingKeyId) == true)
		{
			return null;
		}

		var issuer = trustedIssuers.SingleOrDefault(item =>
			item.Status == "Active"
			&& string.Equals(item.Issuer, parsedToken.Issuer, StringComparison.Ordinal));
		if (issuer is null)
		{
			return null;
		}

		var trustedKeys = await _signingKeys.ResolveAsync(
			issuer,
			signingKeyId,
			signingAlgorithm,
			cancellationToken);
		var key = trustedKeys.SingleOrDefault(item =>
			string.Equals(item.KeyId, signingKeyId, StringComparison.Ordinal)
			&& string.Equals(item.Algorithm, signingAlgorithm, StringComparison.Ordinal)
			&& issuer.AllowedAlgorithms.Contains(item.Algorithm, StringComparer.Ordinal));
		if (key is null || IsSupportedRsaAlgorithm(key.Algorithm) == false)
		{
			return null;
		}

		try
		{
			using var rsa = RSA.Create();
			rsa.ImportFromPem(key.PublicKeyMaterial);
			if (rsa.KeySize < 2048)
			{
				return null;
			}

			var result = await handler.ValidateTokenAsync(
				token,
				new TokenValidationParameters
				{
					ValidateIssuer = true,
					ValidIssuer = issuer.Issuer,
					ValidateAudience = true,
					ValidAudiences = issuer.ExpectedAudiences ?? [issuer.Audience],
					ValidateIssuerSigningKey = true,
					IssuerSigningKey = new RsaSecurityKey(rsa) { KeyId = key.KeyId },
					ValidateLifetime = true,
					RequireExpirationTime = true,
					RequireSignedTokens = true,
					ClockSkew = TimeSpan.FromSeconds(30),
					ValidAlgorithms = [ReadSecurityAlgorithm(key.Algorithm)]
				});
			if (result.IsValid == false)
			{
				return null;
			}

			var principal = result.ClaimsIdentity;
			var subject = principal.FindFirst("sub")?.Value;
			var purpose = principal.FindFirst("token_purpose")?.Value;
			var clientIdentifier = principal.FindFirst("client_id")?.Value;
			var tokenId = principal.FindFirst("jti")?.Value;
			var issuedAt = ReadUnixTime(principal.FindFirst("iat")?.Value);
			var externalTenantIdValue = principal.FindFirst("lab_id")?.Value;
			Guid? externalTenantId = null;
			if (string.IsNullOrWhiteSpace(externalTenantIdValue) == false)
			{
				if (Guid.TryParse(externalTenantIdValue, out var parsedTenantId) == false
					|| parsedTenantId == Guid.Empty)
				{
					return null;
				}

				externalTenantId = parsedTenantId;
			}

			if (string.IsNullOrWhiteSpace(subject) == true
				|| string.IsNullOrWhiteSpace(purpose) == true
				|| string.IsNullOrWhiteSpace(clientIdentifier) == true
				|| string.IsNullOrWhiteSpace(tokenId) == true
				|| issuedAt is null)
			{
				return null;
			}

			var scopes = (principal.FindFirst("scope")?.Value ?? string.Empty)
				.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
			var audiences = parsedToken.Audiences.ToArray();
			var evidence = new ValidatedExternalTokenEvidence(
				integrationId,
				parsedToken.Issuer,
				audiences,
				signingAlgorithm,
				signingKeyId,
				true,
				parsedToken.ValidTo,
				parsedToken.ValidFrom,
				issuedAt,
				purpose,
				subject,
				scopes,
				IntegrationAuthenticationMethod.SignedExternalAssertion,
				parsedToken.Typ,
				clientIdentifier,
				tokenId,
				externalTenantId,
				principal.FindFirst("phone_number")?.Value,
				principal.FindFirst("email")?.Value);
			return evidence;
		}
		catch (Exception exception) when (
			exception is CryptographicException
				or ArgumentException
				or SecurityTokenException
				or InvalidOperationException)
		{
			return null;
		}
	}

	private static DateTime? ReadUnixTime(string? value)
	{
		if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds) == false)
		{
			return null;
		}

		try
		{
			return DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime;
		}
		catch (ArgumentOutOfRangeException)
		{
			return null;
		}
	}

	private static bool IsSupportedRsaAlgorithm(string algorithm)
	{
		return algorithm is "RS256" or "RS384" or "RS512";
	}

	private static string ReadSecurityAlgorithm(string algorithm)
	{
		return algorithm switch
		{
			"RS256" => SecurityAlgorithms.RsaSha256,
			"RS384" => SecurityAlgorithms.RsaSha384,
			"RS512" => SecurityAlgorithms.RsaSha512,
			_ => throw new ArgumentOutOfRangeException(nameof(algorithm))
		};
	}
}
