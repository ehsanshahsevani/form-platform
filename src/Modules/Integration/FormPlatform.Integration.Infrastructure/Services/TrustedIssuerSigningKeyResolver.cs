using System.Security.Cryptography;
using System.Text.Json;
using FormPlatform.Integration.Contracts.ExternalIdentities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace FormPlatform.Integration.Infrastructure.Services;

internal sealed class TrustedIssuerSigningKeyResolver : IDisposable
{
	private const int MaximumDocumentBytes = 1_048_576;
	private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);
	private static readonly TimeSpan UnknownKeyRefreshCooldown = TimeSpan.FromSeconds(30);
	private readonly HttpClient _httpClient;
	private readonly IConfiguration? _configuration;
	private readonly MemoryCache _cache = new(new MemoryCacheOptions { SizeLimit = 512 });

	public TrustedIssuerSigningKeyResolver(HttpClient httpClient, IConfiguration configuration)
	{
		ArgumentNullException.ThrowIfNull(httpClient);
		ArgumentNullException.ThrowIfNull(configuration);
		_httpClient = httpClient;
		_configuration = configuration;
	}

	public TrustedIssuerSigningKeyResolver(HttpClient httpClient)
	{
		ArgumentNullException.ThrowIfNull(httpClient);
		_httpClient = httpClient;
	}

	public Task<IReadOnlyList<TrustedSigningKeyDto>> ResolveAsync(
		TrustedIssuerConfigurationDto issuer,
		string keyId,
		string algorithm,
		CancellationToken cancellationToken)
	{
		return ResolveAsync(
			Guid.NewGuid(),
			issuer,
			keyId,
			algorithm,
			cancellationToken);
	}

	public async Task<IReadOnlyList<TrustedSigningKeyDto>> ResolveAsync(
		Guid integrationId,
		TrustedIssuerConfigurationDto issuer,
		string keyId,
		string algorithm,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(issuer);
		if (integrationId == Guid.Empty
			|| string.IsNullOrWhiteSpace(algorithm) == true
			|| string.IsNullOrWhiteSpace(keyId) == true && algorithm != "HS256")
		{
			return Array.Empty<TrustedSigningKeyDto>();
		}

		var configuredKeys = issuer.TrustedSigningKeys ?? Array.Empty<TrustedSigningKeyDto>();
		var matchingConfiguredKeys = FindMatchingKeys(configuredKeys, keyId, algorithm);
		if (matchingConfiguredKeys.Count > 0)
		{
			if (algorithm != "HS256")
			{
				return matchingConfiguredKeys;
			}

			var resolvedKeys = matchingConfiguredKeys
				.Select(key => ResolveHmacSecret(integrationId, key))
				.Where(key => key is not null)
				.Cast<TrustedSigningKeyDto>()
				.ToArray();
			return resolvedKeys.Length == matchingConfiguredKeys.Count
				? resolvedKeys
				: Array.Empty<TrustedSigningKeyDto>();
		}

		var endpoint = await ResolveJwksUriAsync(issuer, cancellationToken);
		if (endpoint is null)
		{
			return Array.Empty<TrustedSigningKeyDto>();
		}

		var cacheKey = $"{issuer.Issuer}|{endpoint.AbsoluteUri}";
		var keys = await ReadCachedKeysAsync(
			cacheKey,
			endpoint,
			cancellationToken);
		var matches = FindMatchingKeys(keys, keyId, algorithm);
		if (matches.Count > 0)
		{
			return matches;
		}

		var refreshThrottleKey = $"{cacheKey}|unknown-key-refresh";
		if (_cache.TryGetValue(refreshThrottleKey, out bool wasRefreshed) == true && wasRefreshed == true)
		{
			return Array.Empty<TrustedSigningKeyDto>();
		}

		_cache.Set(
			refreshThrottleKey,
			true,
			new MemoryCacheEntryOptions
			{
				AbsoluteExpirationRelativeToNow = UnknownKeyRefreshCooldown,
				Size = 1
			});
		_cache.Remove(cacheKey);
		keys = await ReadCachedKeysAsync(
			cacheKey,
			endpoint,
			cancellationToken);
		return FindMatchingKeys(keys, keyId, algorithm);
	}

	public void Dispose()
	{
		_httpClient.Dispose();
		_cache.Dispose();
	}

	private async Task<IReadOnlyList<TrustedSigningKeyDto>> ReadCachedKeysAsync(
		string cacheKey,
		Uri jwksUri,
		CancellationToken cancellationToken)
	{
		var keys = await _cache.GetOrCreateAsync(
			cacheKey,
			async entry =>
			{
				entry.AbsoluteExpirationRelativeToNow = CacheDuration;
				entry.Size = 1;
				return await ReadJwksAsync(jwksUri, cancellationToken);
			});

		return keys ?? Array.Empty<TrustedSigningKeyDto>();
	}

	private async Task<Uri?> ResolveJwksUriAsync(
		TrustedIssuerConfigurationDto issuer,
		CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(issuer.MetadataAddress) == false)
		{
			var metadataAddress = new Uri(issuer.MetadataAddress, UriKind.Absolute);
			var metadataCacheKey = $"{issuer.Issuer}|{metadataAddress.AbsoluteUri}|metadata";
			var discoveredJwksUri = await _cache.GetOrCreateAsync(
				metadataCacheKey,
				async entry =>
				{
					entry.AbsoluteExpirationRelativeToNow = CacheDuration;
					entry.Size = 1;
					return await ReadMetadataJwksUriAsync(
						metadataAddress,
						issuer.Issuer,
						cancellationToken);
				});
			if (discoveredJwksUri is null)
			{
				return null;
			}

			return discoveredJwksUri;
		}

		if (string.IsNullOrWhiteSpace(issuer.JwksUri) == false
			&& Uri.TryCreate(issuer.JwksUri, UriKind.Absolute, out var configuredUri) == true
			&& IsPublicHttpsUri(configuredUri) == true)
		{
			return configuredUri;
		}

		return null;
	}

	private async Task<Uri?> ReadMetadataJwksUriAsync(
		Uri metadataAddress,
		string expectedIssuer,
		CancellationToken cancellationToken)
	{
		using var metadata = await GetJsonDocumentAsync(metadataAddress, cancellationToken);
		if (metadata is null
			|| metadata.RootElement.TryGetProperty("issuer", out var issuerElement) == false
			|| issuerElement.ValueKind != JsonValueKind.String
			|| string.Equals(issuerElement.GetString(), expectedIssuer, StringComparison.Ordinal) == false
			|| metadata.RootElement.TryGetProperty("jwks_uri", out var jwksElement) == false
			|| jwksElement.ValueKind != JsonValueKind.String
			|| Uri.TryCreate(jwksElement.GetString(), UriKind.Absolute, out var discoveredUri) == false
			|| IsPublicHttpsUri(discoveredUri) == false)
		{
			return null;
		}

		return discoveredUri;
	}

	private async Task<IReadOnlyList<TrustedSigningKeyDto>> ReadJwksAsync(
		Uri jwksUri,
		CancellationToken cancellationToken)
	{
		using var document = await GetJsonDocumentAsync(jwksUri, cancellationToken);
		if (document is null
			|| document.RootElement.TryGetProperty("keys", out var keysElement) == false
			|| keysElement.ValueKind != JsonValueKind.Array)
		{
			return Array.Empty<TrustedSigningKeyDto>();
		}

		var keys = new List<TrustedSigningKeyDto>();
		foreach (var keyElement in keysElement.EnumerateArray())
		{
			var key = ReadRsaKey(keyElement);
			if (key is not null)
			{
				keys.Add(key);
			}
		}

		var hasDuplicateKey = keys
			.GroupBy(key => new { key.KeyId, key.Algorithm })
			.Any(group => group.Count() > 1);
		if (hasDuplicateKey == true)
		{
			return Array.Empty<TrustedSigningKeyDto>();
		}

		return keys;
	}

	private async Task<JsonDocument?> GetJsonDocumentAsync(
		Uri uri,
		CancellationToken cancellationToken)
	{
		try
		{
			using var response = await _httpClient.GetAsync(
				uri,
				HttpCompletionOption.ResponseHeadersRead,
				cancellationToken);
			if (response.IsSuccessStatusCode == false
				|| response.Content.Headers.ContentLength > MaximumDocumentBytes)
			{
				return null;
			}

			await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
			using var boundedStream = new MemoryStream();
			var buffer = new byte[81920];
			while (true)
			{
				var bytesRead = await responseStream.ReadAsync(buffer, cancellationToken);
				if (bytesRead == 0)
				{
					break;
				}

				if (boundedStream.Length + bytesRead > MaximumDocumentBytes)
				{
					return null;
				}

				await boundedStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
			}

			boundedStream.Position = 0;
			return await JsonDocument.ParseAsync(
				boundedStream,
				new JsonDocumentOptions { MaxDepth = 16 },
				cancellationToken);
		}
		catch (Exception exception) when (
			exception is HttpRequestException
				or IOException
				or JsonException
				or UriFormatException
				or TaskCanceledException)
		{
			if (cancellationToken.IsCancellationRequested == true)
			{
				throw;
			}

			return null;
		}
	}

	private static TrustedSigningKeyDto? ReadRsaKey(JsonElement keyElement)
	{
		if (keyElement.ValueKind != JsonValueKind.Object
			|| ReadString(keyElement, "kty") != "RSA"
			|| string.IsNullOrWhiteSpace(ReadString(keyElement, "kid")) == true
			|| IsSignatureKey(keyElement) == false
			|| IsVerificationKey(keyElement) == false)
		{
			return null;
		}

		var keyAlgorithm = ReadString(keyElement, "alg");

		var modulus = ReadString(keyElement, "n");
		var exponent = ReadString(keyElement, "e");
		if (string.IsNullOrWhiteSpace(modulus) == true || string.IsNullOrWhiteSpace(exponent) == true)
		{
			return null;
		}
		if (modulus.Length > 2048 || exponent.Length > 16)
		{
			return null;
		}

		try
		{
			using var rsa = RSA.Create();
			rsa.ImportParameters(new RSAParameters
			{
				Modulus = Base64UrlEncoder.DecodeBytes(modulus),
				Exponent = Base64UrlEncoder.DecodeBytes(exponent)
			});
			if (rsa.KeySize < 2048 || rsa.KeySize > 8192)
			{
				return null;
			}

			var publicKeyPem = PemEncoding.WriteString("PUBLIC KEY", rsa.ExportSubjectPublicKeyInfo());
			return new TrustedSigningKeyDto(
				ReadString(keyElement, "kid") ?? string.Empty,
				keyAlgorithm ?? string.Empty,
				publicKeyPem);
		}
		catch (Exception exception) when (exception is CryptographicException or FormatException or ArgumentException)
		{
			return null;
		}
	}

	private static IReadOnlyList<TrustedSigningKeyDto> FindMatchingKeys(
		IReadOnlyList<TrustedSigningKeyDto> keys,
		string keyId,
		string algorithm)
	{
		return keys
			.Where(key => string.IsNullOrWhiteSpace(keyId) == true
				? algorithm == "HS256"
				: string.Equals(key.KeyId, keyId, StringComparison.Ordinal))
			.Where(key => string.IsNullOrWhiteSpace(key.Algorithm) == true
				|| string.Equals(key.Algorithm, algorithm, StringComparison.Ordinal))
			.Select(key => string.IsNullOrWhiteSpace(key.Algorithm) == true
				? key with { Algorithm = algorithm }
				: key)
			.ToArray();
	}

	private TrustedSigningKeyDto? ResolveHmacSecret(
		Guid integrationId,
		TrustedSigningKeyDto key)
	{
		if (Guid.TryParse(key.SecretReference, out var secretReference) == false
			|| secretReference == Guid.Empty)
		{
			return null;
		}

		var configurationPath =
			$"Authentication:ExternalHmacSecrets:{integrationId:D}:{secretReference:D}";
		var secret = _configuration?[configurationPath];
		if (string.IsNullOrWhiteSpace(secret) == true)
		{
			return null;
		}

		return key with { ResolvedSecretMaterial = secret };
	}

	private static bool IsSignatureKey(JsonElement keyElement)
	{
		if (keyElement.TryGetProperty("use", out var useElement) == false)
		{
			return true;
		}

		if (useElement.ValueKind != JsonValueKind.String)
		{
			return false;
		}

		return string.Equals(useElement.GetString(), "sig", StringComparison.Ordinal);
	}

	private static bool IsVerificationKey(JsonElement keyElement)
	{
		if (keyElement.TryGetProperty("key_ops", out var operationsElement) == false)
		{
			return true;
		}

		if (operationsElement.ValueKind != JsonValueKind.Array)
		{
			return false;
		}

		return operationsElement.EnumerateArray().Any(operation =>
			operation.ValueKind == JsonValueKind.String
				&& string.Equals(operation.GetString(), "verify", StringComparison.Ordinal));
	}

	private static bool IsPublicHttpsUri(Uri uri)
	{
		return uri.Scheme == Uri.UriSchemeHttps
			&& uri.IsDefaultPort == true
			&& string.IsNullOrWhiteSpace(uri.UserInfo) == true
			&& string.IsNullOrWhiteSpace(uri.Fragment) == true;
	}

	private static string? ReadString(JsonElement element, string propertyName)
	{
		if (element.TryGetProperty(propertyName, out var property) == false
			|| property.ValueKind != JsonValueKind.String)
		{
			return null;
		}

		return property.GetString();
	}
}
