namespace FormPlatform.Integration.Domain;

public sealed record TrustedSigningKeyConfiguration(
	string KeyId,
	string Algorithm,
	string PublicKeyMaterial);
