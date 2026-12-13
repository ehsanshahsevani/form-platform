namespace FormPlatform.Identity.Infrastructure.Configuration;

public sealed class JwtAuthenticationSettings
{
	public string Issuer { get; set; } = string.Empty;
	public string ManagementAudience { get; set; } = string.Empty;
	public List<string> RuntimeAudiences { get; set; } = [];
	public string ActiveKeyId { get; set; } = string.Empty;
	public int AccessTokenLifetimeMinutes { get; set; } = 10;
	public List<JwtSigningKeySettings> SigningKeys { get; set; } = [];
}

public sealed class JwtSigningKeySettings
{
	public string KeyId { get; set; } = string.Empty;
	public string? PublicKeyPem { get; set; }
	public string? PrivateKeyPem { get; set; }
}
