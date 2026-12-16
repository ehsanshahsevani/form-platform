using FormPlatform.Identity.Infrastructure.Configuration;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace FormPlatform.Identity.Infrastructure.Services;

public sealed class RsaJwtKeyRing : IDisposable
{
	private readonly List<RSA> _ownedKeys = [];

	private RsaJwtKeyRing(
		string issuer,
		string audience,
		IReadOnlyList<string> runtimeAudiences,
		int accessTokenLifetimeMinutes,
		string activeKeyId,
		SigningCredentials signingCredentials,
		IReadOnlyList<SecurityKey> validationKeys)
	{
		Issuer = issuer;
		Audience = audience;
		RuntimeAudiences = runtimeAudiences;

		ValidAudiences = new[] { audience }
			.Concat(runtimeAudiences)
			.Distinct(StringComparer.Ordinal)
			.ToArray();

		AccessTokenLifetime = TimeSpan.FromMinutes(accessTokenLifetimeMinutes);

		ActiveKeyId = activeKeyId;
		ValidationKeys = validationKeys;
		SigningCredentials = signingCredentials;
	}

	public string Issuer { get; }
	public string Audience { get; }
	public IReadOnlyList<string> RuntimeAudiences { get; }
	public IReadOnlyList<string> ValidAudiences { get; }
	public TimeSpan AccessTokenLifetime { get; }
	public string ActiveKeyId { get; }
	public SigningCredentials SigningCredentials { get; }
	public IReadOnlyList<SecurityKey> ValidationKeys { get; }

	public static RsaJwtKeyRing Create(JwtAuthenticationSettings settings, bool isDevelopment)
	{
		ArgumentNullException.ThrowIfNull(settings);
		if (string.IsNullOrWhiteSpace(settings.Issuer) == true
			|| string.IsNullOrWhiteSpace(settings.ManagementAudience) == true
			|| settings.RuntimeAudiences is null
			|| settings.RuntimeAudiences.Count == 0
			|| settings.RuntimeAudiences.Any(audience => string.IsNullOrWhiteSpace(audience) == true)
			|| settings.RuntimeAudiences.Distinct(StringComparer.Ordinal).Count() != settings.RuntimeAudiences.Count
			|| settings.RuntimeAudiences.Contains(settings.ManagementAudience, StringComparer.Ordinal) == true
			|| settings.AccessTokenLifetimeMinutes <= 0)
		{
			throw new InvalidOperationException("JWT issuer, distinct management and runtime audiences, and a positive token lifetime are required.");
		}

		if (settings.SigningKeys.Count == 0 && isDevelopment == true)
		{
			return CreateDevelopmentKeyRing(settings);
		}

		if (settings.SigningKeys.Count == 0)
		{
			throw new InvalidOperationException("Production JWT signing keys are not configured.");
		}

		return CreateConfiguredKeyRing(settings);
	}

	public void Dispose()
	{
		foreach (var key in _ownedKeys)
		{
			key.Dispose();
		}
	}

	private static RsaJwtKeyRing CreateDevelopmentKeyRing(JwtAuthenticationSettings settings)
	{
		var rsa = RSA.Create(3072);
		var keyId = "development-ephemeral";

		var securityKey = new RsaSecurityKey(rsa)
		{
			KeyId = keyId
		};

		var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.RsaSha256);

		var keyRing = new RsaJwtKeyRing(
			settings.Issuer,
			settings.ManagementAudience,
			settings.RuntimeAudiences.AsReadOnly(),
			settings.AccessTokenLifetimeMinutes,
			keyId,
			credentials,
			[securityKey]);

		keyRing._ownedKeys.Add(rsa);

		return keyRing;
	}

	private static RsaJwtKeyRing CreateConfiguredKeyRing(JwtAuthenticationSettings settings)
	{
		var duplicateKeyIds = settings.SigningKeys
			.GroupBy(key => key.KeyId, StringComparer.Ordinal)
			.Where(group => group.Count() > 1)
			.Any();

		if (duplicateKeyIds == true)
		{
			throw new InvalidOperationException("JWT signing key identifiers must be unique.");
		}

		var validationKeys = new List<SecurityKey>();
		var ownedKeys = new List<RSA>();
		RSA? activeRsa = null;
		JwtSigningKeySettings? activeSettings = null;

		try
		{
			foreach (var keySettings in settings.SigningKeys)
			{
				if (string.IsNullOrWhiteSpace(keySettings.KeyId) == true
					|| string.IsNullOrWhiteSpace(keySettings.PublicKeyPem) == true)
				{
					throw new InvalidOperationException("Each JWT key requires a key identifier and public PEM.");
				}

				var publicRsa = RSA.Create();
				publicRsa.ImportFromPem(keySettings.PublicKeyPem);

				if (publicRsa.KeySize < 2048)
				{
					publicRsa.Dispose();
					throw new InvalidOperationException("JWT RSA keys must be at least 2048 bits.");
				}

				ownedKeys.Add(publicRsa);

				var validationKey = new RsaSecurityKey(publicRsa)
				{
					KeyId = keySettings.KeyId
				};

				validationKeys.Add(validationKey);

				if (string.Equals(keySettings.KeyId, settings.ActiveKeyId, StringComparison.Ordinal) == true)
				{
					if (string.IsNullOrWhiteSpace(keySettings.PrivateKeyPem) == true)
					{
						throw new InvalidOperationException("The active JWT key requires private PEM material.");
					}

					activeRsa = RSA.Create();
					activeRsa.ImportFromPem(keySettings.PrivateKeyPem);

					var publicParameters = publicRsa.ExportParameters(false);
					var privateKeyPublicParameters = activeRsa.ExportParameters(false);
					var publicModulus = publicParameters.Modulus ?? Array.Empty<byte>();
					var privateModulus = privateKeyPublicParameters.Modulus ?? Array.Empty<byte>();
					var publicExponent = publicParameters.Exponent ?? Array.Empty<byte>();
					var privateExponent = privateKeyPublicParameters.Exponent ?? Array.Empty<byte>();

					if (publicModulus.AsSpan().SequenceEqual(privateModulus) == false
						|| publicExponent.AsSpan().SequenceEqual(privateExponent) == false)
					{
						throw new InvalidOperationException("The active JWT private and public keys do not match.");
					}

					ownedKeys.Add(activeRsa);
					activeSettings = keySettings;
				}
			}

			if (activeRsa is null || activeSettings is null)
			{
				throw new InvalidOperationException("The configured active JWT signing key was not found.");
			}

			var activeKey = new RsaSecurityKey(activeRsa)
			{
				KeyId = activeSettings.KeyId
			};

			var credentials = new SigningCredentials(activeKey, SecurityAlgorithms.RsaSha256);
			var keyRing = new RsaJwtKeyRing(
				settings.Issuer,
				settings.ManagementAudience,
				settings.RuntimeAudiences.AsReadOnly(),
				settings.AccessTokenLifetimeMinutes,
				activeSettings.KeyId,
				credentials,
				validationKeys);

			keyRing._ownedKeys.AddRange(ownedKeys);

			return keyRing;
		}
		catch
		{
			foreach (var rsa in ownedKeys)
			{
				rsa.Dispose();
			}

			if (activeRsa is not null && ownedKeys.Contains(activeRsa) == false)
			{
				activeRsa.Dispose();
			}

			throw;
		}
	}
}
