using System.Security.Claims;

namespace FormPlatform.Identity.Contracts.Authentication;

public sealed record JwtAccessTokenRequest(
	string Audience,
	IReadOnlyList<Claim> Claims,
	DateTime IssuedAtUtc,
	DateTime ExpiresAtUtc);

public interface IJwtAccessTokenSigner
{
	Task<string> IssueRuntimeTokenAsync(
		JwtAccessTokenRequest request,
		CancellationToken cancellationToken);
}
