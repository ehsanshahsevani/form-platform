namespace FormPlatform.Identity.Application;

public interface IRefreshTokenFactory
{
	(string Token, string Hash) Create();
	string Hash(string token);
}
