namespace FormPlatform.Integration.Domain.Integrations;

public static class IntegrationClientAuthenticationMethods
{
	public const string ClientSecretBasic = "client_secret_basic";
	public const string ClientSecretPost = "client_secret_post";
	public const string PrivateKeyJwt = "private_key_jwt";

	public static bool IsSupported(string? method)
	{
		return method is ClientSecretBasic or ClientSecretPost or PrivateKeyJwt;
	}
}
