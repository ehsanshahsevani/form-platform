using FormPlatform.Integration.Domain.Identities;
using System.Net;

namespace FormPlatform.Integration.Domain.Security;

public sealed class TrustedIssuerConfiguration
{
	private TrustedIssuerConfiguration()
	{
		Issuer = string.Empty;
		ExpectedAudiences = Array.Empty<string>();
		AllowedAlgorithms = Array.Empty<string>();
		TrustedSigningKeys = Array.Empty<TrustedSigningKeyConfiguration>();
	}

	private TrustedIssuerConfiguration(
		Guid trustedProviderId,
		string issuer,
		IReadOnlyList<string> expectedAudiences,
		string? metadataAddress,
		string? jwksUri,
		IReadOnlyList<string> allowedAlgorithms,
		IReadOnlyList<TrustedSigningKeyConfiguration> trustedSigningKeys,
		DateTime nowUtc)
	{
		TrustedProviderId = trustedProviderId;
		Issuer = issuer;
		ExpectedAudiences = expectedAudiences;
		MetadataAddress = metadataAddress;
		JwksUri = jwksUri;
		AllowedAlgorithms = allowedAlgorithms;
		TrustedSigningKeys = trustedSigningKeys;
		Status = TrustedIssuerStatus.Active;
		CreatedAtUtc = nowUtc;
		UpdatedAtUtc = nowUtc;
	}

	public Guid TrustedProviderId { get; }
	public string Issuer { get; private set; }
	public string Audience
	{
		get
		{
			return ExpectedAudiences[0];
		}
	}
	public IReadOnlyList<string> ExpectedAudiences { get; private set; }
	public string? MetadataAddress { get; private set; }
	public string? JwksUri { get; private set; }
	public IReadOnlyList<string> AllowedAlgorithms { get; private set; }
	public IReadOnlyList<TrustedSigningKeyConfiguration> TrustedSigningKeys { get; private set; }
	public TrustedIssuerStatus Status { get; private set; }
	public DateTime CreatedAtUtc { get; }
	public DateTime UpdatedAtUtc { get; private set; }

	public static TrustedIssuerConfiguration Create(
		string? issuer,
		string? audience,
		IEnumerable<string>? allowedAlgorithms,
		IEnumerable<TrustedSigningKeyConfiguration>? trustedSigningKeys,
		string? metadataAddress = null,
		string? jwksUri = null,
		DateTime? nowUtc = null)
	{
		if (string.IsNullOrWhiteSpace(audience) == true)
		{
			throw new ArgumentException("Trusted audience is required.", nameof(audience));
		}

		return CreateWithAudiences(
			issuer,
			[audience],
			allowedAlgorithms,
			trustedSigningKeys,
			metadataAddress,
			jwksUri,
			nowUtc);
	}

	public static TrustedIssuerConfiguration CreateWithAudiences(
		string? issuer,
		IEnumerable<string>? expectedAudiences,
		IEnumerable<string>? allowedAlgorithms,
		IEnumerable<TrustedSigningKeyConfiguration>? trustedSigningKeys,
		string? metadataAddress = null,
		string? jwksUri = null,
		DateTime? nowUtc = null)
	{
		if (Uri.TryCreate(issuer, UriKind.Absolute, out var issuerUri) == false
			|| issuerUri.Scheme != Uri.UriSchemeHttps
			|| string.IsNullOrWhiteSpace(issuerUri.UserInfo) == false
			|| IsBlockedHost(issuerUri) == true)
		{
			throw new ArgumentException("Trusted issuer must be an absolute public HTTPS URI.", nameof(issuer));
		}

		var audiences = NormalizeRequiredValues(expectedAudiences, nameof(expectedAudiences));
		var algorithms = NormalizeRequiredValues(allowedAlgorithms, nameof(allowedAlgorithms));
		if (algorithms.Any(algorithm => IsAllowedAsymmetricAlgorithm(algorithm) == false) == true)
		{
			throw new ArgumentException(
				"Only explicitly supported asymmetric signing algorithms are allowed.",
				nameof(allowedAlgorithms));
		}

		var normalizedMetadataAddress = ValidateOptionalHttpsEndpoint(metadataAddress, nameof(metadataAddress));
		var normalizedJwksUri = ValidateOptionalHttpsEndpoint(jwksUri, nameof(jwksUri));
		var hasTrustedDiscoveryEndpoint = string.IsNullOrWhiteSpace(normalizedMetadataAddress) == false
			|| string.IsNullOrWhiteSpace(normalizedJwksUri) == false;
		var keys = NormalizeKeys(trustedSigningKeys, hasTrustedDiscoveryEndpoint);

		if (keys.Length == 0 && hasTrustedDiscoveryEndpoint == false)
		{
			throw new ArgumentException(
				"Trusted signing keys or a trusted metadata/JWKS endpoint are required.",
				nameof(trustedSigningKeys));
		}

		if (keys.Any(key => algorithms.Contains(key.Algorithm, StringComparer.Ordinal) == false) == true)
		{
			throw new ArgumentException(
				"Every trusted signing key must use an allowed algorithm.",
				nameof(trustedSigningKeys));
		}

		var createdAtUtc = nowUtc ?? DateTime.UtcNow;
		return new TrustedIssuerConfiguration(
			Guid.NewGuid(),
			issuer!.Trim(),
			Array.AsReadOnly(audiences),
			normalizedMetadataAddress,
			normalizedJwksUri,
			Array.AsReadOnly(algorithms),
			Array.AsReadOnly(keys),
			createdAtUtc);
	}

	public void Disable(DateTime nowUtc)
	{
		if (Status == TrustedIssuerStatus.Disabled)
		{
			return;
		}

		ValidateUpdateTime(nowUtc);
		Status = TrustedIssuerStatus.Disabled;
		UpdatedAtUtc = nowUtc;
	}

	public void Activate(DateTime nowUtc)
	{
		if (Status == TrustedIssuerStatus.Active)
		{
			return;
		}

		ValidateUpdateTime(nowUtc);
		Status = TrustedIssuerStatus.Active;
		UpdatedAtUtc = nowUtc;
	}

	public void ReplaceTrustedSigningKeys(
		IEnumerable<TrustedSigningKeyConfiguration>? trustedSigningKeys,
		DateTime nowUtc)
	{
		var keys = NormalizeKeys(trustedSigningKeys, false);
		if (keys.Any(key => AllowedAlgorithms.Contains(key.Algorithm, StringComparer.Ordinal) == false) == true)
		{
			throw new ArgumentException(
				"Every trusted signing key must use an allowed algorithm.",
				nameof(trustedSigningKeys));
		}

		ValidateUpdateTime(nowUtc);
		TrustedSigningKeys = Array.AsReadOnly(keys);
		UpdatedAtUtc = nowUtc;
	}

	public void UpdateTrustConfiguration(
		string? issuer,
		IEnumerable<string>? expectedAudiences,
		IEnumerable<string>? allowedAlgorithms,
		IEnumerable<TrustedSigningKeyConfiguration>? trustedSigningKeys,
		DateTime nowUtc,
		string? metadataAddress = null,
		string? jwksUri = null)
	{
		var replacement = CreateWithAudiences(
			issuer,
			expectedAudiences,
			allowedAlgorithms,
			trustedSigningKeys,
			metadataAddress,
			jwksUri,
			nowUtc: nowUtc);

		ValidateUpdateTime(nowUtc);
		Issuer = replacement.Issuer;
		ExpectedAudiences = replacement.ExpectedAudiences;
		AllowedAlgorithms = replacement.AllowedAlgorithms;
		TrustedSigningKeys = replacement.TrustedSigningKeys;
		MetadataAddress = replacement.MetadataAddress;
		JwksUri = replacement.JwksUri;
		UpdatedAtUtc = nowUtc;
	}

	public void UpdateDiscoveryEndpoints(
		string? metadataAddress,
		string? jwksUri,
		DateTime nowUtc)
	{
		var normalizedMetadataAddress = ValidateOptionalHttpsEndpoint(
			metadataAddress,
			nameof(metadataAddress));
		var normalizedJwksUri = ValidateOptionalHttpsEndpoint(jwksUri, nameof(jwksUri));
		if (string.IsNullOrWhiteSpace(normalizedMetadataAddress) == true
			&& string.IsNullOrWhiteSpace(normalizedJwksUri) == true
			&& TrustedSigningKeys.Count == 0)
		{
			throw new ArgumentException(
				"Trusted signing keys or a trusted metadata/JWKS endpoint are required.");
		}

		ValidateUpdateTime(nowUtc);
		MetadataAddress = normalizedMetadataAddress;
		JwksUri = normalizedJwksUri;
		UpdatedAtUtc = nowUtc;
	}

	private static bool IsAllowedAsymmetricAlgorithm(string algorithm)
	{
		return algorithm is "RS256" or "RS384" or "RS512";
	}

	private void ValidateUpdateTime(DateTime nowUtc)
	{
		if (nowUtc < UpdatedAtUtc)
		{
			throw new ArgumentOutOfRangeException(nameof(nowUtc), "Update time cannot precede the previous update.");
		}
	}

	private static string? ValidateOptionalHttpsEndpoint(string? endpoint, string parameterName)
	{
		if (string.IsNullOrWhiteSpace(endpoint) == true)
		{
			return null;
		}

		if (Uri.TryCreate(endpoint, UriKind.Absolute, out var endpointUri) == false
			|| endpointUri.Scheme != Uri.UriSchemeHttps
			|| endpointUri.IsDefaultPort == false
			|| string.IsNullOrWhiteSpace(endpointUri.UserInfo) == false
			|| IsBlockedHost(endpointUri) == true)
		{
			throw new ArgumentException(
				"Trusted metadata and JWKS endpoints must be public HTTPS URLs without user information.",
				parameterName);
		}

		return endpointUri.ToString();
	}

	private static bool IsBlockedHost(Uri endpointUri)
	{
		var host = endpointUri.Host;
		if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) == true
			|| host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase) == true
			|| host.EndsWith(".local", StringComparison.OrdinalIgnoreCase) == true
			|| host.EndsWith(".internal", StringComparison.OrdinalIgnoreCase) == true)
		{
			return true;
		}

		if (IPAddress.TryParse(host, out var address) == false)
		{
			return false;
		}

		if (address.IsIPv4MappedToIPv6 == true)
		{
			address = address.MapToIPv4();
		}

		if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
		{
			var bytes = address.GetAddressBytes();
			return bytes[0] < 0x20 || bytes[0] > 0x3f;
		}

		if (IPAddress.IsLoopback(address) == true)
		{
			return true;
		}

		var ipv4Bytes = address.GetAddressBytes();
		return ipv4Bytes[0] == 0
			|| ipv4Bytes[0] == 10
			|| ipv4Bytes[0] == 127
			|| ipv4Bytes[0] == 169 && ipv4Bytes[1] == 254
			|| ipv4Bytes[0] == 172 && ipv4Bytes[1] >= 16 && ipv4Bytes[1] <= 31
			|| ipv4Bytes[0] == 192 && ipv4Bytes[1] == 168
			|| ipv4Bytes[0] == 100 && ipv4Bytes[1] >= 64 && ipv4Bytes[1] <= 127
			|| ipv4Bytes[0] >= 224;
	}

	private static string[] NormalizeRequiredValues(IEnumerable<string>? values, string parameterName)
	{
		if (values is null)
		{
			throw new ArgumentNullException(parameterName);
		}

		var normalizedValues = values
			.Where(value => string.IsNullOrWhiteSpace(value) == false)
			.Select(value => value.Trim())
			.Distinct(StringComparer.Ordinal)
			.ToArray();

		if (normalizedValues.Length == 0)
		{
			throw new ArgumentException("At least one value is required.", parameterName);
		}

		return normalizedValues;
	}

	private static TrustedSigningKeyConfiguration[] NormalizeKeys(
		IEnumerable<TrustedSigningKeyConfiguration>? keys,
		bool allowEmpty)
	{
		if (keys is null)
		{
			if (allowEmpty == true)
			{
				return [];
			}

			throw new ArgumentNullException(nameof(keys));
		}

		var normalizedKeys = keys
			.Where(key => string.IsNullOrWhiteSpace(key.KeyId) == false)
			.Where(key => string.IsNullOrWhiteSpace(key.Algorithm) == false)
			.Where(key => string.IsNullOrWhiteSpace(key.PublicKeyMaterial) == false)
			.Select(key => new TrustedSigningKeyConfiguration(
				key.KeyId.Trim(),
				key.Algorithm.Trim(),
				key.PublicKeyMaterial.Trim()))
			.ToArray();

		if (normalizedKeys.Length == 0 && allowEmpty == false)
		{
			throw new ArgumentException("At least one trusted signing key is required.", nameof(keys));
		}

		if (normalizedKeys.Any(key => key.PublicKeyMaterial.Contains("PRIVATE KEY", StringComparison.OrdinalIgnoreCase)) == true)
		{
			throw new ArgumentException(
				"Trusted signing-key configuration must not contain private key material.",
				nameof(keys));
		}

		if (normalizedKeys.Select(key => key.KeyId).Distinct(StringComparer.Ordinal).Count() != normalizedKeys.Length)
		{
			throw new ArgumentException("Trusted signing key identifiers must be unique.", nameof(keys));
		}

		return normalizedKeys;
	}
}
