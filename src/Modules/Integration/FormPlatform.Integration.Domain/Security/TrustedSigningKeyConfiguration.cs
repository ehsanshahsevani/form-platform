namespace FormPlatform.Integration.Domain.Security;

public sealed record TrustedSigningKeyConfiguration(
	string KeyId,
	string Algorithm,
	string PublicKeyMaterial,
	string? SecretReference = null);
