namespace FormPlatform.Identity.Contracts.Authentication;

public static class IdentityTokenContract
{
	public const string SubjectClaim = "sub";
	public const string SessionIdClaim = "sid";
	public const string TenantIdClaim = "tenant_id";
	public const string TokenIdClaim = "jti";
	public const string IssuedAtClaim = "iat";
	public const string ExpiresAtClaim = "exp";
	public const string IssuerClaim = "iss";
	public const string AudienceClaim = "aud";
	public const string TenantRoleClaim = "tenant_role";
	public const string PlatformRoleClaim = "platform_role";
}
