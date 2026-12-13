namespace FormPlatform.Identity.Application.Tokens;

public interface IRefreshTokenFactory
{
	(string Token, string Hash) Create();
	string Hash(string token);
}
